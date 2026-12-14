using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneracionNumeracionAvalonia.Models;
using GeneracionNumeracionAvalonia.Resources;
using GeneracionNumeracionAvalonia.Services;
using MsBox.Avalonia.Enums;

namespace GeneracionNumeracionAvalonia.ViewModels;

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

    /// <summary>Devuelve la petición si los datos son correctos, o null tras avisar al usuario.</summary>
    async Task<NumberingRequest?> ValidateAsync()
    {
        string? error =
            Start is null ? AppResources.ErrorInicioVacio
            : End is null or <= 0 ? AppResources.ErrorFinMenor0
            : Start >= End ? AppResources.ErrorFinMenorInicio
            : Counters is null or <= 0 ? AppResources.ErrorNumeradores0
            : Counters > End - Start + 1 ? AppResources.ErrorMasNumeradoresQueRegistros
            : null;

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
