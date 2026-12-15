using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace WinIsland;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly ObservableCollection<NoteItem> _notes = new();
    private readonly string _notesPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WinIsland", "notes.json");
    private bool _isExpanded;
    private bool _loadingNote;
    private int _selectedNote = -1;

    public MainWindow()
    {
        InitializeComponent();
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
        UpdateClock();
        LoadNotes();
        NotesList.ItemsSource = _notes;
        RefreshMemoryStats();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e) => PositionIsland();

    private void PositionIsland()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + 8;
    }

    private void UpdateClock() => ClockText.Text = DateTime.Now.ToString("HH:mm");

    private void ExpandButton_Click(object sender, RoutedEventArgs e)
    {
        _isExpanded = !_isExpanded;
        Workspace.Visibility = _isExpanded ? Visibility.Visible : Visibility.Collapsed;
        Width = _isExpanded ? 680 : 380;
        Height = _isExpanded ? 500 : 64;
        ExpandButton.Content = _isExpanded ? "⌃" : "⌄";
        IslandShell.CornerRadius = new CornerRadius(_isExpanded ? 24 : 32);
        PositionIsland();
        if (_isExpanded) RefreshMemoryStats();
    }

    private void ShowPanel(UIElement panel)
    {
        HomePanel.Visibility = Visibility.Collapsed;
        NotesPanel.Visibility = Visibility.Collapsed;
        AiPanel.Visibility = Visibility.Collapsed;
        ControlPanel.Visibility = Visibility.Collapsed;
        panel.Visibility = Visibility.Visible;
    }

    private void HomeTab_Click(object sender, RoutedEventArgs e) => ShowPanel(HomePanel);
    private void NotesTab_Click(object sender, RoutedEventArgs e) => ShowPanel(NotesPanel);
    private void AiTab_Click(object sender, RoutedEventArgs e) => ShowPanel(AiPanel);
    private void ControlTab_Click(object sender, RoutedEventArgs e) => ShowPanel(ControlPanel);

    private void LoadNotes()
    {
        try
        {
            if (!File.Exists(_notesPath)) return;
            var saved = JsonSerializer.Deserialize<NoteItem[]>(File.ReadAllText(_notesPath));
            if (saved is null) return;
            foreach (var note in saved) _notes.Add(note);
        }
        catch { /* A damaged notes file must not prevent the app from opening. */ }
    }

    private void SaveNotes()
    {
        try
        {
            var directory = Path.GetDirectoryName(_notesPath)!;
            Directory.CreateDirectory(directory);
            File.WriteAllText(_notesPath, JsonSerializer.Serialize(_notes));
        }
        catch (IOException) { SystemHint.Text = "Не удалось сохранить заметки. Проверь доступ к папке приложения."; }
        catch (UnauthorizedAccessException) { SystemHint.Text = "Нет доступа к папке заметок."; }
    }

    private void NewNote_Click(object sender, RoutedEventArgs e)
    {
        var note = new NoteItem { Title = "Новая заметка", Body = "" };
        _notes.Insert(0, note);
        NotesList.SelectedIndex = 0;
        ShowPanel(NotesPanel);
        NoteTitle.Focus();
        NoteTitle.SelectAll();
        SaveNotes();
    }

    private void NotesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NotesList.SelectedItem is not NoteItem note) return;
        _selectedNote = _notes.IndexOf(note);
        _loadingNote = true;
        NoteTitle.Text = note.Title;
        NoteBody.Text = note.Body;
        _loadingNote = false;
    }

    private void NoteEditor_Changed(object sender, TextChangedEventArgs e)
    {
        if (_loadingNote || _selectedNote < 0 || _selectedNote >= _notes.Count) return;
        _notes[_selectedNote].Title = string.IsNullOrWhiteSpace(NoteTitle.Text) ? "Без названия" : NoteTitle.Text;
        _notes[_selectedNote].Body = NoteBody.Text;
        NotesList.Items.Refresh();
        SaveNotes();
    }

    private void SendChat_Click(object sender, RoutedEventArgs e) => SendChatMessage();

    private void ChatInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !Keyboard.IsKeyDown(Key.LeftShift) && !Keyboard.IsKeyDown(Key.RightShift))
        {
            e.Handled = true;
            SendChatMessage();
        }
    }

    private void SendChatMessage()
    {
        var message = ChatInput.Text.Trim();
        if (message.Length == 0) return;
        AddChatBubble("Ты", message, true);
        ChatInput.Clear();
        AddChatBubble("Система", "Интерфейс чата готов. Подключение AI-модели ещё не реализовано — добавим выбор провайдера и безопасное хранение ключа в следующем этапе.", false);
    }

    private void AddChatBubble(string author, string message, bool user)
    {
        var card = new Border
        {
            Background = user ? System.Windows.Media.Brushes.DarkSlateBlue : System.Windows.Media.Brushes.Transparent,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(9),
            Margin = new Thickness(0, 3, 0, 7),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = author, FontSize = 10, FontWeight = FontWeights.Bold, Foreground = System.Windows.Media.Brushes.LightSteelBlue },
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(0,3,0,0) }
                }
            }
        };
        ChatMessages.Children.Add(card);
        ChatScroll.ScrollToEnd();
    }

    private void RefreshStats_Click(object sender, RoutedEventArgs e) => RefreshMemoryStats();

    private void RefreshMemoryStats()
    {
        try
        {
            MEMORYSTATUSEX status = new() { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (!GlobalMemoryStatusEx(ref status)) return;
            var used = status.ullTotalPhys - status.ullAvailPhys;
            var percent = status.dwMemoryLoad;
            RamText.Text = $"ОЗУ: {FormatBytes(used)} / {FormatBytes(status.ullTotalPhys)} ({percent}%)";
            RamBar.Value = percent;
            ControlRamText.Text = $"Использование ОЗУ: {percent}%";
            ControlRamBar.Value = percent;
        }
        catch { SystemHint.Text = "Не удалось получить показатели памяти."; }
    }

    private static string FormatBytes(ulong bytes) => $"{bytes / 1024d / 1024 / 1024:0.0} ГБ";

    private void OpenSettings(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch { SystemHint.Text = "Не удалось открыть настройки Windows."; }
    }

    private void Wifi_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:network-wifi");
    private void Bluetooth_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:bluetooth");
    private void Theme_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:personalization-colors");
    private void Vpn_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:network-vpn");
    private void Display_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:display");
    private void Sound_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:sound");
    private void Notifications_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:notifications");
    private void Power_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:powersleep");

    protected override void OnClosed(EventArgs e)
    {
        SaveNotes();
        _clockTimer.Stop();
        base.OnClosed(e);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    public sealed class NoteItem
    {
        public string Title { get; set; } = "Новая заметка";
        public string Body { get; set; } = "";
        public override string ToString() => Title;
    }
}
