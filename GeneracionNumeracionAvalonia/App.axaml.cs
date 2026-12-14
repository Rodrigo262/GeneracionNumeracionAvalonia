using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GeneracionNumeracionAvalonia.Services;
using GeneracionNumeracionAvalonia.ViewModels;
using GeneracionNumeracionAvalonia.Views;
using Microsoft.Extensions.DependencyInjection;

namespace GeneracionNumeracionAvalonia;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = ConfigureServices(desktop);
            var logger = services.GetRequiredService<IAppLogger>();

            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                logger.LogError(e.ExceptionObject as Exception ?? new Exception("Unknown error"), "Unhandled exception");

            desktop.MainWindow = new MainWindow
            {
                DataContext = services.GetRequiredService<MainWindowViewModel>(),
            };

            // Cierra el log (vacía el buffer al archivo) al salir.
            desktop.Exit += (_, _) => services.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    static ServiceProvider ConfigureServices(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var services = new ServiceCollection();
        services.AddSingleton(desktop);
        services.AddSingleton<IAppLogger, SerilogLogger>();
        services.AddSingleton<IMessageBox, MessageBoxService>();
        services.AddSingleton<IFileDialogService, FileDialogService>();
        services.AddSingleton<INumberingExporter, NumberingExporter>();
        services.AddSingleton<IAppLifetime, AppLifetime>();
        services.AddTransient<MainWindowViewModel>();
        return services.BuildServiceProvider();
    }
}
