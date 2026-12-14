using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using GeneracionNumeracionAvalonia.Models;
using GeneracionNumeracionAvalonia.Resources;
using MsBox.Avalonia;
using MsBox.Avalonia.Dto;
using MsBox.Avalonia.Enums;
using Serilog;

namespace GeneracionNumeracionAvalonia.Services;

public interface IMessageBox
{
    Task<ButtonResult> ShowAsync(string title, string message, ButtonEnum buttons, Icon icon);
}

public interface IAppLogger
{
    void LogInformation(string message);
    void LogError(Exception ex, string message);
}

public interface IFileDialogService
{
    /// <summary>Pide al usuario dónde guardar. Devuelve null si cancela.</summary>
    Task<string?> PickSavePathAsync(string suggestedFileName, OutputFormat preferredFormat);
}

public interface IAppLifetime
{
    string Version { get; }
    void Shutdown();
}

public sealed class MessageBoxService(IClassicDesktopStyleApplicationLifetime desktop) : IMessageBox
{
    public Task<ButtonResult> ShowAsync(string title, string message, ButtonEnum buttons, Icon icon)
    {
        var box = MessageBoxManager.GetMessageBoxStandard(new MessageBoxStandardParams
        {
            ContentTitle = title,
            ContentMessage = message,
            ButtonDefinitions = buttons,
            Icon = icon,
            // Ancho fijo y alto según el texto: con el tamaño por defecto el mensaje se cortaba.
            Width = 440,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        });

        // Como diálogo de la ventana principal: queda centrado encima y la bloquea mientras está abierto.
        return desktop.MainWindow is { IsVisible: true } owner
            ? box.ShowWindowDialogAsync(owner)
            : box.ShowAsync();
    }
}

public sealed class SerilogLogger : IAppLogger, IDisposable
{
    readonly Serilog.Core.Logger _logger;

    public SerilogLogger()
    {
        var logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "GeneradorNumeracion");

        // Un archivo por día y solo se guardan los 7 últimos.
        _logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(logDirectory, "GeneradorNumeracion-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();
    }

    public void LogInformation(string message) => _logger.Information(message);

    public void LogError(Exception ex, string message) => _logger.Error(ex, message);

    public void Dispose() => _logger.Dispose();
}

public sealed class FileDialogService(IClassicDesktopStyleApplicationLifetime desktop) : IFileDialogService
{
    public async Task<string?> PickSavePathAsync(string suggestedFileName, OutputFormat preferredFormat)
    {
        if (TopLevel.GetTopLevel(desktop.MainWindow)?.StorageProvider is not { } provider)
            throw new InvalidOperationException(AppResources.ErrorRuta);

        var excel = new FilePickerFileType(AppResources.ArchivoExcel)
        {
            Patterns = ["*.xlsx"],
            MimeTypes = ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"],
            AppleUniformTypeIdentifiers = ["org.openxmlformats.spreadsheetml.sheet"],
        };
        var csv = new FilePickerFileType(AppResources.ArchivoCSV)
        {
            Patterns = ["*.csv"],
            MimeTypes = ["text/csv"],
            AppleUniformTypeIdentifiers = ["public.comma-separated-values-text"],
        };

        // El formato elegido en la ventana va primero, para que sea el seleccionado por defecto.
        List<FilePickerFileType> fileTypes = preferredFormat == OutputFormat.Csv ? [csv, excel] : [excel, csv];

        var file = await provider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = AppResources.GuardarNumerador,
            FileTypeChoices = fileTypes,
            DefaultExtension = preferredFormat.Extension().TrimStart('.'),
            ShowOverwritePrompt = true,
            SuggestedFileName = suggestedFileName,
        });

        return file?.TryGetLocalPath() ?? file?.Path.LocalPath;
    }
}

public sealed class AppLifetime(IClassicDesktopStyleApplicationLifetime desktop) : IAppLifetime
{
    public string Version => ReadVersion();

    public void Shutdown() => desktop.Shutdown();

    internal static string ReadVersion()
    {
        var version = typeof(AppLifetime).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";
        var plus = version.IndexOf('+');
        return plus >= 0 ? version[..plus] : version;
    }
}
