using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using IMovieWin.Diagnostics;

namespace IMovieWin.Views;

/// <summary>
/// Purpose: behaviour of the Projects start screen, ported 1:1 from the template
/// component IMovieStart (starting-page.mjs).
/// Contract: UI only. It raises hand-off events; the host owns project data,
/// library selection, media and editing. Picker order follows the REA trace:
/// choose (row highlights) -> wait 250 ms -> close picker -> hand off the type.
/// Escape and clicking outside cancel without a hand-off (light-dismiss).
/// </summary>
public sealed partial class ProjectsPage : UserControl
{
    /// <summary>_chooseProjectType: 0x1000bd550 dispatch_after 250000000 ns.</summary>
    private const int ChoiceSettleMs = 250;

    private static readonly Brush SelectedRowBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(0xFF, 0xD7, 0xD7, 0xD7));
    private static readonly Brush ClearRowBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);

    private int _choice;      // 0 = none, 1 = Movie, 2 = Trailer
    private int _generation;  // bumps on every close so a stale delayed hand-off is dropped

    public event Action<string>? ProjectsSearch;
    public event Action? MediaRequested;
    public event Action? ProjectsRequested;
    public event Action? LibraryRequested;
    public event Action<int>? ProjectCreateRequested;

    public ProjectsPage() => InitializeComponent();

    private void MediaTab_Click(object sender, RoutedEventArgs e) => MediaRequested?.Invoke();
    private void ProjectsTab_Click(object sender, RoutedEventArgs e) => ProjectsRequested?.Invoke();
    private void LibraryButton_Click(object sender, RoutedEventArgs e) => LibraryRequested?.Invoke();
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ProjectsSearch?.Invoke(SearchBox.Text);

    private void ProjectTypeFlyout_Opened(object sender, object e)
    {
        _choice = 0;
        MovieRow.Background = ClearRowBrush;
        TrailerRow.Background = ClearRowBrush;
        MovieRow.Focus(FocusState.Programmatic);
        AppLog.Info("picker", "opened");
    }

    private void ProjectTypeFlyout_Closed(object sender, object e)
    {
        _generation++;
        _choice = 0;
        CreateNewButton.Focus(FocusState.Programmatic);
        AppLog.Info("picker", "closed");
    }

    private async void PickerRow_Click(object sender, RoutedEventArgs e)
    {
        if (_choice != 0 || sender is not Button row) return; // first choice wins
        int type = int.Parse((string)row.Tag);
        _choice = type;
        row.Background = SelectedRowBrush;
        int generation = ++_generation;
        AppLog.Info("picker", $"chose type={type}");
        await Task.Delay(ChoiceSettleMs);
        if (generation != _generation || !IsLoaded) return; // cancelled or unloaded meanwhile
        ProjectTypeFlyout.Hide();
        ProjectCreateRequested?.Invoke(type);
    }
}
