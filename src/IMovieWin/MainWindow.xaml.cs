using System;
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
}
