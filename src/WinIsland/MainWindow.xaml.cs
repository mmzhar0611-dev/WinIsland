using System;
using System.Windows;
using System.Windows.Threading;

namespace WinIsland;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clockTimer = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };

    private bool _isExpanded;

    public MainWindow()
    {
        InitializeComponent();
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
        UpdateClock();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        PositionIsland();
    }

    private void PositionIsland()
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + 8;
    }

    private void UpdateClock()
    {
        ClockText.Text = DateTime.Now.ToString("HH:mm");
    }

    private void ExpandButton_Click(object sender, RoutedEventArgs e)
    {
        _isExpanded = !_isExpanded;
        ExpandedPanel.Visibility = _isExpanded
            ? Visibility.Visible
            : Visibility.Collapsed;

        Height = _isExpanded ? 154 : 64;
        ExpandButton.Content = _isExpanded ? "⌃" : "⌄";
        IslandShell.CornerRadius = new CornerRadius(_isExpanded ? 24 : 32);
        PositionIsland();
    }

    protected override void OnClosed(EventArgs e)
    {
        _clockTimer.Stop();
        base.OnClosed(e);
    }
}
