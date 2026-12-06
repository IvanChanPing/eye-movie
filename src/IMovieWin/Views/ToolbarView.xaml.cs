using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace IMovieWin.Views;

/// <summary>
/// Purpose: CEToolbarModule port. Each control raises the hand-off named after its REA action
/// selector; the host (MainWindow) owns what happens next.
/// Contract: only the Projects-mode appearance exists in this slice (the observed capture state);
/// the editor/media modes and their toolbar layouts are later slices, so nothing here fakes them.
/// </summary>
public sealed partial class ToolbarView : UserControl
{
    public event Action? MediaRequested;              // toggleModes: segment 0 "Media"
    public event Action? ProjectsRequested;           // toggleModes: segment 1 "Projects"
    public event Action? AllProjectsRequested;        // doAllProjects:
    public event Action? ToggleLibraryRequested;      // toggleLibrary:
    public event Action? ImportRequested;             // showImportPanel:
    public event Action? ProgressInfoRequested;       // doProgressIndicatorInformation:
    public event Action? ShareRequested;              // shareDestinationPicker:

    public ToolbarView() => InitializeComponent();

    private void MediaTab_Click(object sender, RoutedEventArgs e) => MediaRequested?.Invoke();
    private void ProjectsTab_Click(object sender, RoutedEventArgs e) => ProjectsRequested?.Invoke();
    private void AllProjects_Click(object sender, RoutedEventArgs e) => AllProjectsRequested?.Invoke();
    private void ToggleLibrary_Click(object sender, RoutedEventArgs e) => ToggleLibraryRequested?.Invoke();
    private void Import_Click(object sender, RoutedEventArgs e) => ImportRequested?.Invoke();
    private void Progress_Click(object sender, RoutedEventArgs e) => ProgressInfoRequested?.Invoke();
    private void Share_Click(object sender, RoutedEventArgs e) => ShareRequested?.Invoke();
}
