using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneracionNumeracionAvalonia.Models;
using GeneracionNumeracionAvalonia.Resources;
using GeneracionNumeracionAvalonia.Services;
using MsBox.Avalonia.Enums;

namespace GeneracionNumeracionAvalonia.ViewModels;

/// <summary>Un numerador en la vista previa: su título y los números que se muestran.</summary>
public sealed record PreviewColumn(string Title, IReadOnlyList<string> Numbers);

public partial class MainWindowViewModel(
    IMessageBox messageBox,
    IAppLogger logger,
    IFileDialogService fileDialog,
    INumberingExporter exporter,
    IAppLifetime lifetime) : ObservableObject
{
    public IReadOnlyList<string> Extensions { get; } = [AppResources.ArchivoExcel, AppResources.ArchivoCSV];

    // int? porque NumericUpDown deja el valor vacío (null) cuando se borra el campo.
    [ObservableProperty]
    public partial int? Counters { get; set; } = 1;

    [ObservableProperty]
    public partial int? Start { get; set; } = 1;

    [ObservableProperty]
    public partial int? End { get; set; } = 0;

    [ObservableProperty]
    public partial int SelectedFormat { get; set; }

    [ObservableProperty]
    public partial bool IsZeroPadded { get; set; } = true;

    /// <summary>Numeradores que caben en la vista previa; el resto se resume en <see cref="MoreCountersText"/>.</summary>
    public const int MaxPreviewColumns = 8;

    /// <summary>Hueco entre los primeros números y el último en cada talón.</summary>
    public const string PreviewGap = "⋮";

    [ObservableProperty]
    public partial IReadOnlyList<PreviewColumn> PreviewColumns { get; private set; } = [];

    [ObservableProperty]
    public partial string? MoreCountersText { get; private set; }

    [ObservableProperty]
    public partial string? SummaryText { get; private set; }

    /// <summary>Error de los datos introducidos, mostrado junto a los campos mientras se escribe.</summary>
    [ObservableProperty]
    public partial string? InputError { get; private set; }

    /// <summary>Aviso de números que no se incluirán porque el reparto no es exacto.</summary>
    [ObservableProperty]
    public partial string? RemainderText { get; private set; }

    /// <summary>True mientras falta el rango: la vista previa muestra una indicación en lugar de talones.</summary>
    [ObservableProperty]
    public partial bool IsPreviewEmpty { get; private set; } = true;

    partial void OnCountersChanged(int? value) => UpdatePreview();

    partial void OnStartChanged(int? value) => UpdatePreview();

    partial void OnEndChanged(int? value) => UpdatePreview();

    partial void OnIsZeroPaddedChanged(bool value) => UpdatePreview();

    [RelayCommand]
    async Task GenerateAsync()
    {
        try
        {
            var request = await ValidateAsync();
            if (request is null)
                return;

            var path = await fileDialog.PickSavePathAsync(request.SuggestedFileName(), (OutputFormat)SelectedFormat);
            if (string.IsNullOrEmpty(path))
            {
                logger.LogInformation("User cancelled file selection.");
                return;
            }

            // El usuario puede cambiar el tipo de archivo en el diálogo: manda la extensión elegida.
            var format = OutputFormatExtensions.FromPath(path) ?? (OutputFormat)SelectedFormat;
            if (OutputFormatExtensions.FromPath(path) is null)
                path += format.Extension();

            if (format == OutputFormat.Excel && !request.FitsInExcel)
            {
                await ShowErrorAsync(AppResources.ErrorLimiteExcel);
                return;
            }

            await exporter.ExportAsync(request, format, path);
            logger.LogInformation($"Generated {format} file with {request.Counters} counters from {request.Start} to {request.End}.");

            await messageBox.ShowAsync(AppResources.Aviso, AppResources.GuardadoCorrectamente, ButtonEnum.Ok, Icon.Success);
            ResetValues();
        }
        catch (IOException e)
        {
            logger.LogError(e, nameof(GenerateAsync));
            await ShowErrorAsync($"{AppResources.ErrorGuardar}\n{e.Message}");
        }
        catch (Exception e)
        {
            logger.LogError(e, nameof(GenerateAsync));
            await ShowErrorAsync($"{AppResources.ErrorGenerico}\n{e.Message}");
        }
    }

    [RelayCommand]
    async Task ShutdownAsync()
    {
        var result = await messageBox.ShowAsync(AppResources.Aviso, AppResources.SalirPregunta, ButtonEnum.YesNo, Icon.Question);
        if (result == ButtonResult.Yes)
        {
            logger.LogInformation("Quitting app.");
            lifetime.Shutdown();
        }
    }

    [RelayCommand]
    Task ShowVersionAsync() =>
        messageBox.ShowAsync(AppResources.Aviso, string.Format(AppResources.Version, lifetime.Version), ButtonEnum.Ok, Icon.Info);

    /// <summary>Primer error de los datos introducidos, o null si son correctos.</summary>
    string? FindError() =>
        Start is null ? AppResources.ErrorInicioVacio
        : End is null or <= 0 ? AppResources.ErrorFinMenor0
        : Start >= End ? AppResources.ErrorFinMenorInicio
        : Counters is null or <= 0 ? AppResources.ErrorNumeradores0
        : Counters > End - Start + 1 ? AppResources.ErrorMasNumeradoresQueRegistros
        : null;

    /// <summary>Recalcula la vista previa, el resumen y los avisos con los datos actuales.</summary>
    void UpdatePreview()
    {
        // Sin fin todavía (al abrir o tras generar) no hay nada que avisar: se muestra la indicación.
        bool rangeMissing = End is null or 0;
        var error = rangeMissing ? null : FindError();

        InputError = error;
        IsPreviewEmpty = rangeMissing || error is not null;
        if (IsPreviewEmpty)
        {
            PreviewColumns = [];
            MoreCountersText = SummaryText = RemainderText = null;
            return;
        }

        var request = new NumberingRequest(Start!.Value, End!.Value, Counters!.Value, IsZeroPadded);
        int rows = request.RowsPerCounter;
        var es = CultureInfo.GetCultureInfo("es-ES");

        PreviewColumns = Enumerable.Range(0, Math.Min(request.Counters, MaxPreviewColumns))
            .Select(column =>
            {
                int first = request.Start + (rows * column);
                int last = first + rows - 1;
                IReadOnlyList<string> numbers = rows <= 3
                    ? [.. Enumerable.Range(first, rows).Select(request.Format)]
                    : [request.Format(first), request.Format(first + 1), PreviewGap, request.Format(last)];
                return new PreviewColumn(AppResources.Numerador + (column + 1), numbers);
            })
            .ToList();

        int hidden = request.Counters - MaxPreviewColumns;
        MoreCountersText = hidden > 0 ? string.Format(es, AppResources.MasNumeradores, hidden) : null;
        SummaryText = string.Format(es, AppResources.Resumen,
            request.Counters.ToString("N0", es), rows.ToString("N0", es), (request.Counters * rows).ToString("N0", es));
        RemainderText = request.Remainder switch
        {
            0 => null,
            1 => AppResources.SobraUno,
            _ => string.Format(es, AppResources.SobranVarios, request.Remainder.ToString("N0", es)),
        };
    }

    /// <summary>Devuelve la petición si los datos son correctos, o null tras avisar al usuario.</summary>
    async Task<NumberingRequest?> ValidateAsync()
    {
        var error = FindError();
        if (error is not null)
        {
            logger.LogInformation(error);
            await ShowErrorAsync(error);
            return null;
        }

        var request = new NumberingRequest(Start!.Value, End!.Value, Counters!.Value, IsZeroPadded);
        if (request.Remainder != 0)
        {
            var message = string.Format(AppResources.DescuadreRegistroNumeradores, request.Remainder);
            logger.LogInformation(message);
            var answer = await messageBox.ShowAsync(AppResources.Aviso, message, ButtonEnum.YesNo, Icon.Warning);
            if (answer != ButtonResult.Yes)
                return null;
        }

        return request;
    }

    Task ShowErrorAsync(string message) =>
        messageBox.ShowAsync(AppResources.Error, message, ButtonEnum.Ok, Icon.Error);

    void ResetValues()
    {
        Start = 1;
        End = 0;
        Counters = 1;
        SelectedFormat = (int)OutputFormat.Excel;
    }
}
