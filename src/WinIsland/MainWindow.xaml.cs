using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace WinIsland;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _clipboardTimer = new() { Interval = TimeSpan.FromMilliseconds(900) };
    private readonly DispatcherTimer _focusTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _petAnimationTimer = new() { Interval = TimeSpan.FromMilliseconds(160) };
    private readonly DispatcherTimer _systemStatsTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly DispatcherTimer _hoverExpandTimer = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private readonly DispatcherTimer _hoverCollapseTimer = new() { Interval = TimeSpan.FromMilliseconds(320) };
    private long _lastIdleTime, _lastKernelTime, _lastUserTime;
    private bool _hasCpuSample;
    private int _petAnimationFrame;
    private readonly ObservableCollection<NoteItem> _notes = new();
    private readonly ObservableCollection<ClipboardItem> _clipboardItems = new();
    private readonly ObservableCollection<PetItem> _pets = new();
    private readonly string _dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WinIsland");
    private string NotesPath => Path.Combine(_dataDirectory, "notes.json");
    private string ClipboardPath => Path.Combine(_dataDirectory, "clipboard.json");
    private string PetsPath => Path.Combine(_dataDirectory, "pets.json");
    private string ThemePath => Path.Combine(_dataDirectory, "theme.json");
    private bool _isExpanded, _loadingNote, _clipboardEnabled, _timerRunning;
    private Color _themeBackground = Color.FromRgb(11, 13, 18);
    private Color _themeCard = Color.FromRgb(41, 42, 48);
    private Color _themeAccent = Color.FromRgb(145, 167, 255);
    private int _selectedNote = -1;
    private int _remainingSeconds = 25 * 60;

    public MainWindow()
    {
        InitializeComponent();
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
        _clipboardTimer.Tick += (_, _) => CaptureClipboardIfEnabled();
        _focusTimer.Tick += (_, _) => TickFocusTimer();
        _petAnimationTimer.Tick += (_, _) => AnimateShelfPet();
        _petAnimationTimer.Start();
        _systemStatsTimer.Tick += (_, _) => RefreshMemoryStats();
        _hoverExpandTimer.Tick += HoverExpand_Tick;
        _hoverCollapseTimer.Tick += HoverCollapse_Tick;
        _systemStatsTimer.Start();
        UpdateClock();
        LoadNotes();
        LoadClipboardHistory();
        PetsList.ItemsSource = _pets;
        LoadPets();
        LoadTheme();
        NotesList.ItemsSource = _notes;
        ClipboardList.ItemsSource = _clipboardItems;
        RefreshMemoryStats();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e) => PositionIsland();

    private void Island_DragMove(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); }
            catch (InvalidOperationException) { }
        }
    }
    private void PositionIsland()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + 8;
    }
    private void UpdateClock() => ClockText.Text = DateTime.Now.ToString("HH:mm");

    private void ExpandButton_Click(object sender, RoutedEventArgs e) => SetIslandExpanded(!_isExpanded);

    private void Island_MouseEnter(object sender, MouseEventArgs e)
    {
        _hoverCollapseTimer.Stop();
        if (!_isExpanded) _hoverExpandTimer.Start();
    }

    private void Island_MouseLeave(object sender, MouseEventArgs e)
    {
        _hoverExpandTimer.Stop();
        if (_isExpanded) _hoverCollapseTimer.Start();
    }

    private void SetIslandExpanded(bool expanding)
    {
        if (_isExpanded == expanding) return;
        _isExpanded = expanding;
        if (expanding) Workspace.Visibility = Visibility.Visible;
        ExpandButton.Content = expanding ? "⌃" : "⌄";
        IslandShell.CornerRadius = new CornerRadius(expanding ? 26 : 32);
        ApplyGlass(false);
        if (expanding) RefreshMemoryStats();
        AnimateIslandSize(expanding);
    }

    private void HoverExpand_Tick(object? sender, EventArgs e)
    {
        _hoverExpandTimer.Stop();
        if (IslandShell.IsMouseOver && !_isExpanded) SetIslandExpanded(true);
    }

    private void HoverCollapse_Tick(object? sender, EventArgs e)
    {
        _hoverCollapseTimer.Stop();
        if (!IslandShell.IsMouseOver && _isExpanded) SetIslandExpanded(false);
    }

    private void AnimateIslandSize(bool expanding)
    {
        var targetWidth = expanding ? 940.0 : 260.0;
        var targetHeight = expanding ? 650.0 : 72.0;
        var duration = TimeSpan.FromMilliseconds(360);
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        var widthAnimation = new DoubleAnimation(Width, targetWidth, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.Stop
        };
        var heightAnimation = new DoubleAnimation(Height, targetHeight, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.Stop
        };

        widthAnimation.Completed += (_, _) =>
        {
            Width = targetWidth;
            Height = targetHeight;
            if (!expanding) Workspace.Visibility = Visibility.Collapsed;
            PositionIsland();
        };

        BeginAnimation(WidthProperty, widthAnimation);
        BeginAnimation(HeightProperty, heightAnimation);
    }

    private void ShowPanel(UIElement panel)
    {
        HomePanel.Visibility = Visibility.Collapsed;
        ClipboardPanel.Visibility = Visibility.Collapsed;
        ShelfPanel.Visibility = Visibility.Collapsed;
        TextPanel.Visibility = Visibility.Collapsed;
        NotesPanel.Visibility = Visibility.Collapsed;
        TimerPanel.Visibility = Visibility.Collapsed;
        AiPanel.Visibility = Visibility.Collapsed;
        ControlPanel.Visibility = Visibility.Collapsed;
        panel.Visibility = Visibility.Visible;

        var activeButton = panel == HomePanel ? HomeNavButton
            : panel == ClipboardPanel ? ClipboardNavButton
            : panel == ShelfPanel ? ShelfNavButton
            : panel == TextPanel ? TextNavButton
            : panel == NotesPanel ? NotesNavButton
            : panel == TimerPanel ? TimerNavButton
            : panel == AiPanel ? AiNavButton
            : ControlNavButton;

        Button[] navigationButtons =
        {
            HomeNavButton, ClipboardNavButton, ShelfNavButton, TextNavButton,
            NotesNavButton, TimerNavButton, AiNavButton, ControlNavButton
        };

        foreach (var button in navigationButtons)
        {
            var selected = button == activeButton;
            button.Background = selected
                ? new SolidColorBrush(Color.FromRgb(48, 53, 72))
                : Brushes.Transparent;
            button.Foreground = selected
                ? Brushes.White
                : new SolidColorBrush(Color.FromRgb(155, 157, 167));
        }
    }
    private void HomeTab_Click(object sender, RoutedEventArgs e) => ShowPanel(HomePanel);
    private void ClipboardTab_Click(object sender, RoutedEventArgs e) => ShowPanel(ClipboardPanel);
    private void ShelfTab_Click(object sender, RoutedEventArgs e) => ShowPanel(ShelfPanel);
    private void TextTab_Click(object sender, RoutedEventArgs e) => ShowPanel(TextPanel);
    private void NotesTab_Click(object sender, RoutedEventArgs e) => ShowPanel(NotesPanel);
    private void TimerTab_Click(object sender, RoutedEventArgs e) => ShowPanel(TimerPanel);
    private void AiTab_Click(object sender, RoutedEventArgs e) => ShowPanel(AiPanel);
    private void ControlTab_Click(object sender, RoutedEventArgs e) => ShowPanel(ControlPanel);


    private void LoadPets()
    {
        try
        {
            if (File.Exists(PetsPath))
            {
                var saved = JsonSerializer.Deserialize<PetItem[]>(File.ReadAllText(PetsPath));
                if (saved != null) foreach (var pet in saved)
                {
                    if (pet.Emoji == "✳")
                    {
                        pet.Emoji = "claudecode";
                        pet.Name = "Claude Code";
                        pet.Color = "#D97757";
                    }
                    _pets.Add(pet);
                }
            }
        }
        catch { SystemHint.Text = "Не удалось загрузить список питомцев."; }
        if (_pets.Count == 0)
        {
            _pets.Add(new PetItem { Name = "Котик", Emoji = "🐱", IsVisible = true });
            SavePets();
        }
        if (_pets.Count > 0) PetsList.SelectedIndex = 0;
        UpdateActivePet();
    }
    private void SavePets()
    {
        try { Directory.CreateDirectory(_dataDirectory); File.WriteAllText(PetsPath, JsonSerializer.Serialize(_pets)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { PetMoodText.Text = "Не удалось сохранить питомцев."; }
    }
    private void AddPet_Click(object sender, RoutedEventArgs e)
    {
        if (PetPicker.SelectedItem is not ComboBoxItem choice) return;
        var emoji = choice.Tag?.ToString() ?? "🐾";
        var name = choice.Content?.ToString() ?? "Питомец";
        var pet = new PetItem { Name = name, Emoji = emoji, IsVisible = true, Color = emoji == "◕" ? "#FFD54A" : emoji == "claudecode" ? "#D97757" : "#91A7FF" };
        _pets.Add(pet);
        PetsList.SelectedItem = pet;
        SavePets(); UpdateActivePet();
    }
    private void RemovePet_Click(object sender, RoutedEventArgs e)
    {
        if (PetsList.SelectedItem is not PetItem pet) return;
        var index = _pets.IndexOf(pet);
        _pets.Remove(pet);
        if (_pets.Count == 0) _pets.Add(new PetItem { Name = "Котик", Emoji = "🐱", IsVisible = true });
        PetsList.SelectedIndex = Math.Min(index, _pets.Count - 1);
        SavePets(); UpdateActivePet();
    }
    private void PetsList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateActivePet();
    private void PetVisibility_Changed(object sender, RoutedEventArgs e)
    {
        if (PetsList?.SelectedItem is not PetItem pet || PetVisibleCheck == null) return;
        pet.IsVisible = PetVisibleCheck.IsChecked == true;
        SavePets(); UpdateActivePet();
    }
    private void HideActivePet_Click(object sender, RoutedEventArgs e)
    {
        if (PetsList.SelectedItem is not PetItem pet) return;
        pet.IsVisible = false;
        PetVisibleCheck.IsChecked = false;
        SavePets(); UpdateActivePet();
    }
    private void UpdateActivePet()
    {
        if (ActivePetEmoji == null || ActivePetName == null) return;
        if (PetsList?.SelectedItem is not PetItem pet || !pet.IsVisible)
        {
            ActivePetEmoji.Text = "＋";
            ActivePetEmoji.Visibility = Visibility.Visible;
            ActivePetClaudePath.Visibility = Visibility.Collapsed;
            ActivePetName.Text = "Питомец скрыт";
            PetMoodText.Text = "Выбери питомца и включи отображение.";
            if (PetVisibleCheck != null) PetVisibleCheck.IsChecked = false;
            return;
        }
        var isClaudeCode = pet.Emoji == "claudecode";
        ActivePetEmoji.Visibility = isClaudeCode ? Visibility.Collapsed : Visibility.Visible;
        ActivePetClaudePath.Visibility = isClaudeCode ? Visibility.Visible : Visibility.Collapsed;
        ActivePetEmoji.Text = isClaudeCode ? "" : pet.Emoji;
        ActivePetVisual.RenderTransform = new ScaleTransform(1, 1);
        var mascotBrush = TryHexColor(pet.Color, out var petColor) ? new SolidColorBrush(petColor) : new SolidColorBrush(_themeAccent);
        ActivePetEmoji.Foreground = mascotBrush;
        ActivePetClaudePath.Fill = mascotBrush;
        PetColorInput.Text = pet.Color;
        ActivePetName.Text = pet.Name;
        PetMoodText.Text = "Твой компаньон на полке ✨";
        if (PetVisibleCheck != null) PetVisibleCheck.IsChecked = true;
    }
    private void AnimateShelfPet()
    {
        if (PetsList?.SelectedItem is not PetItem pet || !pet.IsVisible || ActivePetVisual == null) return;
        _petAnimationFrame = (_petAnimationFrame + 1) % 24;
        var pulse = 1.0 + 0.045 * Math.Sin(_petAnimationFrame * Math.PI / 12.0);
        ActivePetVisual.RenderTransform = new ScaleTransform(pulse, pulse);
        if (pet.Emoji == "◕")
        {
            ActivePetEmoji.Text = (_petAnimationFrame % 4) switch
            {
                0 => "◕",
                1 => "◔",
                2 => "◑",
                _ => "◔"
            };
        }
        else if (pet.Emoji == "claudecode")
        {
            ActivePetClaudePath.Opacity = 0.86 + 0.14 * pulse;
        }
    }

    private void Pet_MouseEnter(object sender, MouseEventArgs e)
    {
        if (PetsList.SelectedItem is PetItem pet && pet.IsVisible)
            PetMoodText.Text = pet.Emoji switch
            {
                "◕" => "Пакман охотится за точками! 🟡",
                "claudecode" => "Claude Code готов помочь с кодом. 🧡",
                _ => $"{pet.Name} машет тебе лапкой!"
            };
    }

    private void LoadTheme()
    {
        try
        {
            if (File.Exists(ThemePath))
            {
                var theme = JsonSerializer.Deserialize<ThemeSettings>(File.ReadAllText(ThemePath));
                if (theme != null)
                {
                    ThemeBackgroundInput.Text = theme.Background;
                    ThemeCardInput.Text = theme.Card;
                    ThemeAccentInput.Text = theme.Accent;
                    GlassEnabledCheck.IsChecked = theme.GlassEnabled;
                    FoldedOpacitySlider.Value = theme.FoldedOpacity;
                    ExpandedOpacitySlider.Value = theme.ExpandedOpacity;
                    IslandScaleSlider.Value = theme.Scale;
                }
            }
        }
        catch { ThemeStatus.Text = "Не удалось прочитать тему; используются стандартные цвета."; }
        ApplyThemeColors(ThemeBackgroundInput.Text, ThemeCardInput.Text, ThemeAccentInput.Text, false);
        ApplyGlass(false);
        ApplyIslandScale(false);
    }
    private void SaveTheme()
    {
        try
        {
            Directory.CreateDirectory(_dataDirectory);
            File.WriteAllText(ThemePath, JsonSerializer.Serialize(new ThemeSettings
            {
                Background = ThemeBackgroundInput.Text, Card = ThemeCardInput.Text, Accent = ThemeAccentInput.Text,
                GlassEnabled = GlassEnabledCheck.IsChecked == true,
                FoldedOpacity = (int)FoldedOpacitySlider.Value,
                ExpandedOpacity = (int)ExpandedOpacitySlider.Value,
                Scale = IslandScaleSlider.Value
            }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ThemeStatus.Text = "Не удалось сохранить тему."; }
    }
    private static bool TryHexColor(string value, out Color color)
    {
        color = Colors.Transparent;
        var hex = (value ?? "").Trim().TrimStart('#');
        if (hex.Length != 6 || !uint.TryParse(hex, System.Globalization.NumberStyles.HexNumber,
            System.Globalization.CultureInfo.InvariantCulture, out var rgb)) return false;
        color = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return true;
    }
    private void ApplyThemeColors(string backgroundHex, string cardHex, string accentHex, bool showStatus)
    {
        if (!TryHexColor(backgroundHex, out var background) ||
            !TryHexColor(cardHex, out var card) ||
            !TryHexColor(accentHex, out var accent))
        {
            if (showStatus) ThemeStatus.Text = "Неверный формат. Используй HEX вида #91A7FF.";
            return;
        }
        _themeBackground = background;
        _themeCard = card;
        _themeAccent = accent;
        var card2 = Color.FromRgb((byte)Math.Min(255, card.R + 13), (byte)Math.Min(255, card.G + 13), (byte)Math.Min(255, card.B + 13));
        Resources["Panel"] = new SolidColorBrush(card);
        Resources["Panel2"] = new SolidColorBrush(card2);
        Resources["Muted"] = new SolidColorBrush(Color.FromRgb(
            (byte)((card.R + 146) / 2), (byte)((card.G + 147) / 2), (byte)((card.B + 157) / 2)));
        Resources["Accent"] = new SolidColorBrush(accent);
        ApplyGlass(false);
        ClockText.Foreground = new SolidColorBrush(accent);
        ActivePetName.Foreground = new SolidColorBrush(accent);
        if (showStatus) ThemeStatus.Text = "Тема применена и сохранена. ✨";
    }
    private void ApplyGlass(bool save)
    {
        if (IslandShell == null || FoldedOpacitySlider == null || ExpandedOpacitySlider == null) return;
        var enabled = GlassEnabledCheck.IsChecked == true;
        var percent = _isExpanded ? ExpandedOpacitySlider.Value : FoldedOpacitySlider.Value;
        byte alpha = enabled ? (byte)Math.Clamp((int)Math.Round(percent * 2.55), 0, 255) : (byte)255;
        IslandShell.Background = new SolidColorBrush(Color.FromArgb(alpha, _themeBackground.R, _themeBackground.G, _themeBackground.B));
        IslandShell.BorderBrush = enabled
            ? new SolidColorBrush(Color.FromArgb(150, 225, 235, 255))
            : new SolidColorBrush(Color.FromArgb(53, 255, 255, 255));
        var panelAlpha = enabled ? (byte)205 : (byte)255;
        var panel2Alpha = enabled ? (byte)218 : (byte)255;
        Resources["Panel"] = new SolidColorBrush(Color.FromArgb(panelAlpha, _themeCard.R, _themeCard.G, _themeCard.B));
        var card2 = Color.FromRgb((byte)Math.Min(255, _themeCard.R + 13), (byte)Math.Min(255, _themeCard.G + 13), (byte)Math.Min(255, _themeCard.B + 13));
        Resources["Panel2"] = new SolidColorBrush(Color.FromArgb(panel2Alpha, card2.R, card2.G, card2.B));
        GlassStatus.Text = enabled
            ? $"Стекло включено · прозрачность {percent:0}%"
            : "Стекло выключено · обычные плотные поверхности";
        if (save) SaveTheme();
    }
    private void GlassSettings_Changed(object sender, RoutedEventArgs e)
    {
        ApplyGlass(true);
    }
    private void GlassSettings_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded) return;
        ApplyGlass(true);
    }
    private void ApplyIslandScale(bool save)
    {
        if (IslandScaleSlider == null || ScaleStatus == null) return;
        var scale = IslandScaleSlider.Value / 100.0;
        LayoutTransform = new ScaleTransform(scale, scale);
        ScaleStatus.Text = $"{IslandScaleSlider.Value:0}%";
        if (save) SaveTheme();
    }
    private void IslandScale_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded) return;
        ApplyIslandScale(true);
    }
    private void ApplyTheme_Click(object sender, RoutedEventArgs e)
    {
        ApplyThemeColors(ThemeBackgroundInput.Text, ThemeCardInput.Text, ThemeAccentInput.Text, true);
        if (ThemeStatus.Text.StartsWith("Тема применена")) { SaveTheme(); ApplyGlass(false); }
    }
    private void ThemePreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string accent)
        {
            ThemeAccentInput.Text = accent;
            ApplyTheme_Click(sender, e);
        }
    }
    private void ResetTheme_Click(object sender, RoutedEventArgs e)
    {
        ThemeBackgroundInput.Text = "#0B0D12";
        ThemeCardInput.Text = "#292A30";
        ThemeAccentInput.Text = "#91A7FF";
        ApplyTheme_Click(sender, e);
    }
    private void ApplyPetColor_Click(object sender, RoutedEventArgs e)
    {
        if (PetsList.SelectedItem is not PetItem pet) return;
        if (!TryHexColor(PetColorInput.Text, out var color))
        {
            PetMoodText.Text = "Нужен HEX-цвет вида #FFD54A.";
            return;
        }
        pet.Color = PetColorInput.Text.Trim();
        ActivePetEmoji.Foreground = new SolidColorBrush(color);
        ActivePetClaudePath.Fill = new SolidColorBrush(color);
        PetsList.Items.Refresh();
        SavePets();
        PetMoodText.Text = "Цвет питомца обновлён! 🎨";
    }

    private void LoadNotes()
    {
        try
        {
            if (!File.Exists(NotesPath)) return;
            var saved = JsonSerializer.Deserialize<NoteItem[]>(File.ReadAllText(NotesPath));
            if (saved != null) foreach (var note in saved) _notes.Add(note);
        }
        catch { SystemHint.Text = "Не удалось прочитать файл заметок; приложение продолжит работу."; }
    }
    private void SaveNotes()
    {
        try { Directory.CreateDirectory(_dataDirectory); File.WriteAllText(NotesPath, JsonSerializer.Serialize(_notes)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { SystemHint.Text = "Не удалось сохранить заметки."; }
    }
    private void NewNote_Click(object sender, RoutedEventArgs e)
    {
        var note = new NoteItem { Title = "Новая заметка" };
        _notes.Insert(0, note);
        NotesList.SelectedIndex = 0;
        ShowPanel(NotesPanel);
        NoteTitle.Focus(); NoteTitle.SelectAll();
        SaveNotes();
    }
    private void DeleteNote_Click(object sender, RoutedEventArgs e)
    {
        if (NotesList.SelectedItem is not NoteItem note) return;
        var index = _notes.IndexOf(note);
        _notes.Remove(note);
        _selectedNote = -1;
        _loadingNote = true; NoteTitle.Clear(); NoteBody.Clear(); _loadingNote = false;
        if (_notes.Count > 0) NotesList.SelectedIndex = Math.Min(index, _notes.Count - 1);
        SaveNotes();
    }
    private void NotesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NotesList.SelectedItem is not NoteItem note) return;
        _selectedNote = _notes.IndexOf(note);
        _loadingNote = true; NoteTitle.Text = note.Title; NoteBody.Text = note.Body; _loadingNote = false;
    }
    private void NoteEditor_Changed(object sender, TextChangedEventArgs e)
    {
        if (_loadingNote || _selectedNote < 0 || _selectedNote >= _notes.Count) return;
        _notes[_selectedNote].Title = string.IsNullOrWhiteSpace(NoteTitle.Text) ? "Без названия" : NoteTitle.Text;
        _notes[_selectedNote].Body = NoteBody.Text;
        NotesList.Items.Refresh(); SaveNotes();
    }

    private void ClipboardCapture_Changed(object sender, RoutedEventArgs e)
    {
        _clipboardEnabled = ClipboardCaptureCheck.IsChecked == true;
        if (_clipboardEnabled) _clipboardTimer.Start(); else _clipboardTimer.Stop();
        SystemHint.Text = _clipboardEnabled
            ? "История буфера включена. Данные остаются на этом ПК."
            : "История буфера выключена.";
    }
    private void CaptureClipboardIfEnabled()
    {
        if (!_clipboardEnabled || !IsLoaded) return;
        try
        {
            if (!Clipboard.ContainsText()) return;
            var value = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(value) || value.Length > 12000) return;
            if (_clipboardItems.Count > 0 && _clipboardItems[0].Content == value) return;
            _clipboardItems.Insert(0, new ClipboardItem { Content = value, CreatedAt = DateTime.Now });
            while (_clipboardItems.Count > 100) _clipboardItems.RemoveAt(_clipboardItems.Count - 1);
            SaveClipboardHistory();
            ApplyClipboardFilter();
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException) { }
    }
    private void LoadClipboardHistory()
    {
        try
        {
            if (!File.Exists(ClipboardPath)) return;
            var saved = JsonSerializer.Deserialize<ClipboardItem[]>(File.ReadAllText(ClipboardPath));
            if (saved != null) foreach (var item in saved.Take(100)) _clipboardItems.Add(item);
        }
        catch { /* Ignore malformed local history. */ }
    }
    private void SaveClipboardHistory()
    {
        try { Directory.CreateDirectory(_dataDirectory); File.WriteAllText(ClipboardPath, JsonSerializer.Serialize(_clipboardItems)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { SystemHint.Text = "Не удалось сохранить историю буфера."; }
    }
    private void ClipboardSearch_Changed(object sender, TextChangedEventArgs e) => ApplyClipboardFilter();
    private void ApplyClipboardFilter()
    {
        var query = ClipboardSearch.Text?.Trim() ?? "";
        var filtered = _clipboardItems.Where(x => query.Length == 0 || x.Content.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        ClipboardList.ItemsSource = filtered;
    }
    private void ClipboardList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ClipboardList.SelectedItem is not ClipboardItem item) return;
        try { Clipboard.SetText(item.Content); SystemHint.Text = "Текст возвращён в буфер обмена."; }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException) { SystemHint.Text = "Не удалось записать в буфер обмена."; }
    }
    private void ClearClipboard_Click(object sender, RoutedEventArgs e)
    {
        _clipboardItems.Clear(); SaveClipboardHistory(); ApplyClipboardFilter();
    }

    private void TextToolInput_Changed(object sender, TextChangedEventArgs e)
    {
        var value = TextToolInput.Text ?? "";
        var words = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        TextStats.Text = $"{value.Length} символов · {words} слов";
    }
    private void TransformText(Func<string, string> transform)
    {
        try { TextToolInput.Text = transform(TextToolInput.Text); TextToolInput.CaretIndex = TextToolInput.Text.Length; }
        catch (Exception ex) when (ex is JsonException or FormatException) { SystemHint.Text = "Не удалось выполнить преобразование: проверь исходный текст."; }
    }
    private void UpperText_Click(object sender, RoutedEventArgs e) => TransformText(s => s.ToUpperInvariant());
    private void LowerText_Click(object sender, RoutedEventArgs e) => TransformText(s => s.ToLowerInvariant());
    private void TitleText_Click(object sender, RoutedEventArgs e) => TransformText(s => System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(s.ToLower()));
    private void RemoveLines_Click(object sender, RoutedEventArgs e) => TransformText(s => string.Join(" ", s.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)));
    private void TrimSpaces_Click(object sender, RoutedEventArgs e) => TransformText(s => string.Join(" ", s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
    private void JsonPretty_Click(object sender, RoutedEventArgs e) => TransformText(s => JsonSerializer.Serialize(JsonDocument.Parse(s).RootElement, new JsonSerializerOptions { WriteIndented = true }));
    private void JsonCompact_Click(object sender, RoutedEventArgs e) => TransformText(s => JsonSerializer.Serialize(JsonDocument.Parse(s).RootElement));
    private void Base64Decode_Click(object sender, RoutedEventArgs e) => TransformText(s => Encoding.UTF8.GetString(Convert.FromBase64String(s.Trim())));
    private void Base64Encode_Click(object sender, RoutedEventArgs e) => TransformText(s => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)));
    private void CopyText_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(TextToolInput.Text ?? ""); SystemHint.Text = "Результат скопирован."; }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException) { SystemHint.Text = "Не удалось скопировать текст."; }
    }

    private void TimerPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !int.TryParse(button.Tag?.ToString(), out var minutes)) return;
        _focusTimer.Stop(); _timerRunning = false; _remainingSeconds = minutes * 60; UpdateTimerDisplay();
        TimerTaskDisplay.Text = GetTimerTask();
        TimerStatus.Text = $"Установлено {minutes} минут · {GetTimerTask()}.";
    }
    private void TimerStartPause_Click(object sender, RoutedEventArgs e)
    {
        _timerRunning = !_timerRunning;
        TimerTaskDisplay.Text = GetTimerTask();
        if (_timerRunning) { _focusTimer.Start(); TimerStatus.Text = $"Фокус-сессия идёт: {GetTimerTask()}."; }
        else { _focusTimer.Stop(); TimerStatus.Text = "Таймер на паузе."; }
    }
    private void TimerReset_Click(object sender, RoutedEventArgs e)
    {
        _focusTimer.Stop(); _timerRunning = false; _remainingSeconds = 25 * 60; UpdateTimerDisplay(); TimerTaskDisplay.Text = GetTimerTask(); TimerStatus.Text = "Таймер сброшен.";
    }
    private void TickFocusTimer()
    {
        if (_remainingSeconds > 0) _remainingSeconds--;
        UpdateTimerDisplay();
        if (_remainingSeconds == 0)
        {
            _focusTimer.Stop(); _timerRunning = false; TimerStatus.Text = $"Задача «{GetTimerTask()}» завершена! Сделай небольшой перерыв.";
            System.Media.SystemSounds.Asterisk.Play();
            MessageBox.Show(this, "Фокус-сессия завершена.", "WinIsland", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
    private string GetTimerTask() => string.IsNullOrWhiteSpace(TimerTaskInput.Text) ? "Фокус-сессия" : TimerTaskInput.Text.Trim();
    private void UpdateTimerDisplay()
    {
        TimerDisplay.Text = $"{_remainingSeconds / 60:00}:{_remainingSeconds % 60:00}";
        if (TimerTaskDisplay != null) TimerTaskDisplay.Text = GetTimerTask();
    }

    private void SendChat_Click(object sender, RoutedEventArgs e) => SendChatMessage();
    private void ChatInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !Keyboard.IsKeyDown(Key.LeftShift) && !Keyboard.IsKeyDown(Key.RightShift))
        { e.Handled = true; SendChatMessage(); }
    }
    private void SendChatMessage()
    {
        var message = ChatInput.Text.Trim();
        if (message.Length == 0) return;
        AddChatBubble("Ты", message, true); ChatInput.Clear();
        AddChatBubble("WinIsland", "Чат-интерфейс работает, но AI-провайдер пока не подключён. Это будет отдельная настройка.", false);
    }
    private void AddChatBubble(string author, string message, bool user)
    {
        var card = new Border
        {
            Background = user ? Brushes.DarkSlateBlue : Brushes.Transparent, CornerRadius = new CornerRadius(10),
            Padding = new Thickness(9), Margin = new Thickness(0, 3, 0, 7),
            Child = new StackPanel { Children =
            {
                new TextBlock { Text = author, FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brushes.LightSteelBlue },
                new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White, Margin = new Thickness(0,3,0,0) }
            }}
        };
        ChatMessages.Children.Add(card); ChatScroll.ScrollToEnd();
    }

    private void RefreshStats_Click(object sender, RoutedEventArgs e) => RefreshMemoryStats();
    private void RefreshMemoryStats()
    {
        try
        {
            MEMORYSTATUSEX status = new() { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (GlobalMemoryStatusEx(ref status))
            {
                var used = status.ullTotalPhys - status.ullAvailPhys;
                var percent = status.dwMemoryLoad;
                RamText.Text = $"ОЗУ: {FormatBytes(used)} / {FormatBytes(status.ullTotalPhys)} ({percent}%)";
                RamBar.Value = percent;
                ControlRamText.Text = $"Использование ОЗУ: {percent}%";
                ControlRamBar.Value = percent;
            }
            if (GetSystemTimes(out var idle, out var kernel, out var user))
            {
                if (_hasCpuSample)
                {
                    var idleDelta = idle - _lastIdleTime;
                    var totalDelta = (kernel - _lastKernelTime) + (user - _lastUserTime);
                    if (totalDelta > 0)
                    {
                        var cpu = Math.Clamp((int)Math.Round(100.0 * (totalDelta - idleDelta) / totalDelta), 0, 100);
                        SystemCpuText.Text = $"Процессор: {cpu}%";
                        SystemCpuBar.Value = cpu;
                        ControlCpuText.Text = $"Загрузка процессора: {cpu}%";
                        ControlCpuBar.Value = cpu;
                    }
                }
                _lastIdleTime = idle; _lastKernelTime = kernel; _lastUserTime = user; _hasCpuSample = true;
            }
        }
        catch { SystemHint.Text = "Не удалось получить показатели системы."; }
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

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        SaveNotes(); SaveClipboardHistory(); SavePets(); _clockTimer.Stop(); _clipboardTimer.Stop(); _focusTimer.Stop(); _petAnimationTimer.Stop(); _systemStatsTimer.Stop(); _hoverExpandTimer.Stop(); _hoverCollapseTimer.Stop();
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out long idleTime, out long kernelTime, out long userTime);

    public sealed class ThemeSettings { public string Background { get; set; } = "#0B0D12"; public string Card { get; set; } = "#292A30"; public string Accent { get; set; } = "#91A7FF"; public bool GlassEnabled { get; set; } = true; public int FoldedOpacity { get; set; } = 94; public int ExpandedOpacity { get; set; } = 92; public double Scale { get; set; } = 100; }
    public sealed class PetItem { public string Name { get; set; } = "Котик"; public string Emoji { get; set; } = "🐱"; public bool IsVisible { get; set; } = true; public string Color { get; set; } = "#91A7FF"; public string DisplayName => Emoji == "claudecode" ? $"🟠  {Name}" : $"{Emoji}  {Name}"; }
    public sealed class NoteItem { public string Title { get; set; } = "Новая заметка"; public string Body { get; set; } = ""; }
    public sealed class ClipboardItem
    {
        public string Content { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public string Preview => Content.Length > 95 ? Content[..95].Replace("\r", " ").Replace("\n", " ") + "…" : Content.Replace("\r", " ").Replace("\n", " ");
    }
}