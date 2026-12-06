using System;
using System.Linq;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using IMovieWin.Diagnostics;

namespace IMovieWin;

/// <summary>Purpose: size/centre the window and act as the host for the Projects
/// screen's hand-off events (template events projects-search, media-request,
/// projects-request, project-library-request, project-create-request).
/// Contract: this slice only logs the hand-offs; project creation, library
/// selection and the editor are later slices, so nothing here fakes them.</summary>
public sealed partial class MainWindow : Window
{
    private const int DefaultWidth = 1280;
    private const int DefaultHeight = 800;

    public MainWindow()
    {
        InitializeComponent();
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        int w = Math.Min(DefaultWidth, area.Width), h = Math.Min(DefaultHeight, area.Height);
        AppWindow.MoveAndResize(new RectInt32(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h));

        // Mac-style window (user 2026-12-06): no Windows title bar or caption buttons. The toolbar's own
        // red/yellow/green buttons close/minimize/zoom, and its empty space drags the window.
        var presenter = AppWindow.Presenter as OverlappedPresenter;
        presenter?.SetBorderAndTitleBar(true, false);
        Toolbar.CloseWindowRequested += () => { AppLog.Info("window", "close (red)"); Close(); };
        Toolbar.MinimizeWindowRequested += () => { AppLog.Info("window", "minimize (yellow)"); presenter?.Minimize(); };
        Toolbar.ZoomWindowRequested += () =>
        {
            if (presenter is null) return;
            if (presenter.State == OverlappedPresenterState.Maximized) presenter.Restore(); else presenter.Maximize();
            AppLog.Info("window", $"zoom (green) -> {presenter.State}");
        };
        Toolbar.SizeChanged += (_, _) => UpdateDragRegions();
        Toolbar.LayoutUpdated += (_, _) => UpdateDragRegions();

        Projects.ProjectsSearch += q => AppLog.Info("host", $"projects-search query={q}");
        Toolbar.MediaRequested += () => AppLog.Info("host", "media-request (toggleModes: Media)");
        Toolbar.ProjectsRequested += () => AppLog.Info("host", "projects-request (toggleModes: Projects)");
        Toolbar.AllProjectsRequested += () => AppLog.Info("host", "doAllProjects");
        Toolbar.ToggleLibraryRequested += () => AppLog.Info("host", "toggleLibrary");
        Toolbar.ImportRequested += () => AppLog.Info("host", "showImportPanel");
        Toolbar.ProgressInfoRequested += () => AppLog.Info("host", "doProgressIndicatorInformation");
        Toolbar.ShareRequested += () => AppLog.Info("host", "shareDestinationPicker");
        Projects.LibraryRequested += () => AppLog.Info("host", "project-library-request");
        Projects.ProjectCreateRequested += t => AppLog.Info("host", $"project-create-request type={t}");
    }

    private string _lastDragRegions = "";

    /// <summary>Marks the empty toolbar areas as the window caption (drag + double-click zoom) via
    /// InputNonClientPointerSource, in physical pixels. Logged when they change so drag issues are visible.</summary>
    private void UpdateDragRegions()
    {
        if (Toolbar.XamlRoot is null) return;
        double scale = Toolbar.XamlRoot.RasterizationScale;
        var rects = Toolbar.GetEmptyAreas()
            .Select(r => new RectInt32((int)Math.Round(r.X * scale), (int)Math.Round(r.Y * scale),
                                       (int)Math.Round(r.Width * scale), (int)Math.Round(r.Height * scale)))
            .Where(r => r.Width > 0 && r.Height > 0).ToArray();
        string key = string.Join(";", rects.Select(r => $"{r.X},{r.Y},{r.Width},{r.Height}"));
        if (key == _lastDragRegions) return;
        _lastDragRegions = key;
        InputNonClientPointerSource.GetForWindowId(AppWindow.Id).SetRegionRects(NonClientRegionKind.Caption, rects);
        AppLog.Info("window", $"drag regions {key}");
    }
}
