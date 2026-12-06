using System;
using Microsoft.UI.Xaml;
using IMovieWin.Diagnostics;

namespace IMovieWin;

/// <summary>Purpose: app entry. Creates the single main window and routes any
/// unhandled exception into <see cref="AppLog"/> so crashes are visible in the log.</summary>
public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) => AppLog.Error("unhandled", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => AppLog.Error("domain-unhandled", e.ExceptionObject as Exception);
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        AppLog.Info("app", $"launched log={AppLog.FilePath}");
        _window = new MainWindow();
        _window.Activate();
    }
}
