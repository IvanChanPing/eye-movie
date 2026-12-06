using System;
using System.Collections.Generic;
using Windows.Foundation;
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

    public event Action? CloseWindowRequested;       // red
    public event Action? MinimizeWindowRequested;    // yellow
    public event Action? ZoomWindowRequested;        // green

    public ToolbarView() => InitializeComponent();

    /// <summary>Empty toolbar areas (window-relative DIPs) between the interactive groups. The host
    /// turns these into window drag regions, so buttons keep receiving clicks.</summary>
    public List<Rect> GetEmptyAreas()
    {
        var spans = new List<(double L, double R)>();
        foreach (FrameworkElement el in new FrameworkElement[] { WindowButtons, LeftItems, ModeSwitch, ProjectTitle, RightItems })
        {
            if (el.Visibility != Visibility.Visible || el.ActualWidth <= 0) continue;
            var b = el.TransformToVisual(null).TransformBounds(new Rect(0, 0, el.ActualWidth, el.ActualHeight));
            spans.Add((b.Left - 4, b.Right + 4));
        }
        spans.Sort((a, b) => a.L.CompareTo(b.L));
        var top = TransformToVisual(null).TransformPoint(new Point(0, 0));
        var gaps = new List<Rect>();
        double x = top.X;
        foreach (var (l, r) in spans)
        {
            if (l > x) gaps.Add(new Rect(x, top.Y, l - x, ActualHeight));
            x = Math.Max(x, r);
        }
        if (top.X + ActualWidth > x) gaps.Add(new Rect(x, top.Y, top.X + ActualWidth - x, ActualHeight));
        return gaps;
    }

    private void WindowButtons_PointerEntered(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e) => SetWindowGlyphs(1);
    private void WindowButtons_PointerExited(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e) => SetWindowGlyphs(0);
    private void SetWindowGlyphs(double opacity) { CloseGlyph.Opacity = opacity; MinimizeGlyph.Opacity = opacity; ZoomGlyph.Opacity = opacity; }
    private void CloseWindow_Click(object sender, RoutedEventArgs e) => CloseWindowRequested?.Invoke();
    private void MinimizeWindow_Click(object sender, RoutedEventArgs e) => MinimizeWindowRequested?.Invoke();
    private void ZoomWindow_Click(object sender, RoutedEventArgs e) => ZoomWindowRequested?.Invoke();

    private void MediaTab_Click(object sender, RoutedEventArgs e) => MediaRequested?.Invoke();
    private void ProjectsTab_Click(object sender, RoutedEventArgs e) => ProjectsRequested?.Invoke();
    private void AllProjects_Click(object sender, RoutedEventArgs e) => AllProjectsRequested?.Invoke();
    private void ToggleLibrary_Click(object sender, RoutedEventArgs e) => ToggleLibraryRequested?.Invoke();
    private void Import_Click(object sender, RoutedEventArgs e) => ImportRequested?.Invoke();
    private void Progress_Click(object sender, RoutedEventArgs e) => ProgressInfoRequested?.Invoke();
    private void Share_Click(object sender, RoutedEventArgs e) => ShareRequested?.Invoke();
}
