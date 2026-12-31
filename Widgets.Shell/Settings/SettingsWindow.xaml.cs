using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Widgets.Core.Models;
using Widgets.Shell.Tray;
using Widgets.Shell.Weather;

namespace Widgets.Shell.Settings;

public sealed record WidgetEditorItem(
    string GroupId,
    string WidgetId,
    string Kind,
    string Title,
    bool IsVisible,
    WidgetAppearanceConfig Appearance);

public sealed record SettingsHubOptions(
    IReadOnlyList<string> Themes,
    string CurrentTheme,
    IReadOnlyList<string> LayoutPresets,
    string? ActiveLayoutPreset,
    IReadOnlyList<TrayGroupItem> Groups,
    bool IsPaused,
    bool HasPhotoWidget,
    Action<string> OnThemeChanged,
    Action<string> OnLayoutPresetChanged,
    Action<string, bool> OnGroupVisibilityChanged,
    Action<bool> OnSetAllGroupsVisibility,
    Action OnResetPositions,
    Action OnTogglePause,
    Action? OnRefreshPhoto,
    Action? OnPickPhotoFolder,
    Action OnResetAll,
    Action OnExit,
    Action<WeatherUserSettings>? OnWeatherSettingsSaved = null);

public partial class SettingsWindow : Window
{
    private const string SavedKeyMask = "••••••••";

    private static readonly string[] ClockVariants =
    [
        "Classic",
        "Minimal Mono",
        "Stacked Date",
        "Accent Pill",
        "Analog Wall"
    ];

    private static readonly Dictionary<string, (string Label, string FileName, bool AllowClear)> StorageMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["habits"] = ("Habits Tracker", "habits.json", true),
            ["habit"] = ("Habits Tracker", "habits.json", true),
            ["habit-tracker"] = ("Habits Tracker", "habits.json", true),
            ["todo"] = ("To-Do", "todo.json", true),
            ["notes"] = ("Notes", "notes.json", true),
            ["weather"] = ("Weather Settings", "weather-settings.json", true),
            ["photo"] = ("Random Photo", "photo-settings.json", false),
            ["randomphoto"] = ("Random Photo", "photo-settings.json", false)
        };

    private readonly ObservableCollection<WidgetEditorItem> _items;
    private readonly Action<WidgetEditorItem> _onChanged;
    private readonly Action<string> _onResetGroup;
    private readonly WeatherSettingsStore _weatherSettingsStore = new();

    private SettingsHubOptions? _hubOptions;
    private string? _currentStorageFileName;
    private bool _isSyncing;
    private bool _weatherKeyDirty;

    public SettingsWindow(
        IEnumerable<WidgetEditorItem> items,
        Action<WidgetEditorItem> onChanged,
        Action<string> onResetGroup,
        SettingsHubOptions? hubOptions = null)
    {
        InitializeComponent();
        _onChanged = onChanged;
        _onResetGroup = onResetGroup;
        _hubOptions = hubOptions;

        _items = new ObservableCollection<WidgetEditorItem>(items);
        WidgetList.ItemsSource = _items;

        FontFamilyBox.AddHandler(
            System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
            new TextChangedEventHandler((_, _) => PushChange()));

        ApplyHubOptions(hubOptions);

        if (_items.Count > 0)
            WidgetList.SelectedIndex = 0;
    }

    private WidgetEditorItem? Selected => WidgetList.SelectedItem as WidgetEditorItem;

    public void ApplyHubOptions(SettingsHubOptions? options)
    {
        _hubOptions = options;

        if (options is null)
        {
            AppControlBar.Visibility = Visibility.Collapsed;
            PickPhotoFolderButton.IsEnabled = false;
            return;
        }

        AppControlBar.Visibility = Visibility.Visible;
        _isSyncing = true;
        try
        {
            ThemeBox.ItemsSource = options.Themes;
            ThemeBox.SelectedItem = options.Themes.FirstOrDefault(t =>
                string.Equals(t, options.CurrentTheme, StringComparison.OrdinalIgnoreCase))
                ?? options.CurrentTheme;

            LayoutBox.ItemsSource = options.LayoutPresets;
            LayoutBox.SelectedItem = string.IsNullOrWhiteSpace(options.ActiveLayoutPreset)
                ? options.LayoutPresets.FirstOrDefault()
                : options.LayoutPresets.FirstOrDefault(p =>
                    string.Equals(p, options.ActiveLayoutPreset, StringComparison.OrdinalIgnoreCase))
                    ?? options.ActiveLayoutPreset;

            LockLayoutCheckBox.IsChecked = options.IsPaused;
            PickPhotoFolderButton.IsEnabled = options.HasPhotoWidget && options.OnPickPhotoFolder is not null;
        }
        finally
        {
            _isSyncing = false;
        }
    }

    public void ReplaceItems(IEnumerable<WidgetEditorItem> items, string? preferredGroupId = null)
    {
        var list = items.ToList();
        var targetGroupId = preferredGroupId ?? Selected?.GroupId;

        _isSyncing = true;
        try
        {
            _items.Clear();
            foreach (var item in list)
                _items.Add(item);

            if (_items.Count == 0)
                return;

            var idx = targetGroupId is null
                ? 0
                : list.FindIndex(x => string.Equals(x.GroupId, targetGroupId, StringComparison.OrdinalIgnoreCase));

            WidgetList.SelectedIndex = idx >= 0 ? idx : 0;
        }
        finally
        {
            _isSyncing = false;
        }

        if (Selected is not null)
            LoadSelectedIntoEditor(Selected);
    }

    private void LoadSelectedIntoEditor(WidgetEditorItem item)
    {
        _isSyncing = true;
        try
        {
            VisibleCheckBox.IsChecked = item.IsVisible;
            FontFamilyBox.Text = item.Appearance.FontFamily ?? "Segoe UI";
            FontSizeSlider.Value = item.Appearance.FontSize ?? 16;
            OpacitySlider.Value = item.Appearance.BackgroundOpacity ?? 0.88;
            BgHexBox.Text = item.Appearance.BackgroundHex ?? "#0B0C10";
            TextHexBox.Text = item.Appearance.TextHex ?? "#F8FAFC";

            ClockVariantText.Text = NormalizeClockVariant(item.Appearance.ClockVariant);
            ClockVariantPanel.Visibility = string.Equals(item.Kind, "clock", StringComparison.OrdinalIgnoreCase)
                ? Visibility.Visible
                : Visibility.Collapsed;

            SyncWeatherPanel(item);
            SyncStoragePanel(item);
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void SyncStoragePanel(WidgetEditorItem item)
    {
        var kind = item.Kind.Trim().ToLowerInvariant();
        if (!StorageMap.TryGetValue(kind, out var meta))
        {
            _currentStorageFileName = null;
            WidgetStoragePanel.Visibility = Visibility.Collapsed;
            return;
        }

        _currentStorageFileName = meta.FileName;
        StorageTitleText.Text = $"{meta.Label} Data";
        ClearStorageDataButton.Visibility = meta.AllowClear ? Visibility.Visible : Visibility.Collapsed;
        WidgetStoragePanel.Visibility = Visibility.Visible;

        var path = GetStoragePath(meta.FileName);
        StoragePathText.Text = File.Exists(path)
            ? $"Storage: {path}"
            : $"Storage: {path} (not created yet)";
    }

    private static string GetStoragePath(string fileName) =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DesktopWidgets",
            fileName);

    private void OpenStorageFolder_Click(object sender, RoutedEventArgs e)
    {
        var folder = Path.GetDirectoryName(GetStoragePath(_currentStorageFileName ?? "habits.json"))!;
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo
        {
            FileName = folder,
            UseShellExecute = true
        });
    }

    private void ClearStorageData_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_currentStorageFileName))
            return;

        var result = System.Windows.MessageBox.Show(
            this,
            $"Delete saved data file '{_currentStorageFileName}'?",
            StorageTitleText.Text,
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
            return;

        var path = GetStoragePath(_currentStorageFileName);
        if (File.Exists(path))
            File.Delete(path);

        if (Selected is not null)
            SyncStoragePanel(Selected);
    }

    private void SyncWeatherPanel(WidgetEditorItem item)
    {
        bool isWeather = string.Equals(item.Kind, "weather", StringComparison.OrdinalIgnoreCase);
        WeatherSettingsPanel.Visibility = isWeather ? Visibility.Visible : Visibility.Collapsed;

        if (!isWeather)
            return;

        var saved = _weatherSettingsStore.Load();
        WeatherCityBox.Text = saved.LocationName;
        WeatherLatBox.Text = saved.Latitude.ToString(CultureInfo.InvariantCulture);
        WeatherLonBox.Text = saved.Longitude.ToString(CultureInfo.InvariantCulture);

        WeatherApiKeyBox.Password = string.IsNullOrWhiteSpace(saved.ProtectedApiKeyBase64)
            ? string.Empty
            : SavedKeyMask;
        _weatherKeyDirty = false;
    }

    private void WeatherApiKeyBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_isSyncing)
            return;

        _weatherKeyDirty = true;
    }

    private void ClearWeatherKey_Click(object sender, RoutedEventArgs e)
    {
        _isSyncing = true;
        try
        {
            WeatherApiKeyBox.Password = string.Empty;
            _weatherKeyDirty = true;
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void SaveWeatherSettings_Click(object sender, RoutedEventArgs e)
    {
        var current = _weatherSettingsStore.Load();

        double lat = double.TryParse(
            WeatherLatBox.Text,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var parsedLat)
            ? parsedLat
            : current.Latitude;

        double lon = double.TryParse(
            WeatherLonBox.Text,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var parsedLon)
            ? parsedLon
            : current.Longitude;

        string? protectedKey = current.ProtectedApiKeyBase64;
        if (_weatherKeyDirty)
        {
            var rawPassword = WeatherApiKeyBox.Password;
            protectedKey = string.IsNullOrWhiteSpace(rawPassword) || rawPassword == SavedKeyMask
                ? null
                : WeatherSettingsStore.ProtectApiKey(rawPassword);
        }

        var updated = new WeatherUserSettings(
            LocationName: string.IsNullOrWhiteSpace(WeatherCityBox.Text) ? "Local" : WeatherCityBox.Text.Trim(),
            Latitude: lat,
            Longitude: lon,
            ProtectedApiKeyBase64: protectedKey);

        _weatherSettingsStore.Save(updated);
        _weatherKeyDirty = false;

        _hubOptions?.OnWeatherSettingsSaved?.Invoke(updated);
    }

    private void ThemeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isSyncing || _hubOptions is null || ThemeBox.SelectedItem is not string theme) return;
        _hubOptions.OnThemeChanged(theme);
    }

    private void LayoutBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isSyncing || _hubOptions is null || LayoutBox.SelectedItem is not string preset) return;
        _hubOptions.OnLayoutPresetChanged(preset);
    }

    private void LockLayout_Click(object sender, RoutedEventArgs e)
    {
        if (_isSyncing || _hubOptions is null) return;
        _hubOptions.OnTogglePause();
    }

    private void ResetAll_Click(object sender, RoutedEventArgs e) => _hubOptions?.OnResetAll();
    private void ExitApp_Click(object sender, RoutedEventArgs e) => _hubOptions?.OnExit();

    private void WidgetList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isSyncing || Selected is null) return;
        LoadSelectedIntoEditor(Selected);
    }

    private void PrevClockVariant_Click(object sender, RoutedEventArgs e) => StepClockVariant(-1);

    private void NextClockVariant_Click(object sender, RoutedEventArgs e) => StepClockVariant(1);

    private void StepClockVariant(int delta)
    {
        if (_isSyncing || Selected is null) return;

        var current = NormalizeClockVariant(ClockVariantText.Text);
        var idx = Array.FindIndex(ClockVariants, v => string.Equals(v, current, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) idx = 0;

        var nextIdx = (idx + delta + ClockVariants.Length) % ClockVariants.Length;
        ClockVariantText.Text = ClockVariants[nextIdx];
        PushChange();
    }

    private void Control_Changed(object sender, RoutedEventArgs e) => PushChange();
    private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => PushChange();
    private void Box_TextChanged(object sender, TextChangedEventArgs e) => PushChange();

    private void PushChange()
    {
        if (_isSyncing || Selected is null) return;

        var current = Selected;
        var isClock = string.Equals(current.Kind, "clock", StringComparison.OrdinalIgnoreCase);

        var updated = current with
        {
            IsVisible = VisibleCheckBox.IsChecked ?? true,
            Appearance = new WidgetAppearanceConfig(
                BackgroundHex: NormalizeHex(BgHexBox.Text),
                BackgroundOpacity: Math.Round(OpacitySlider.Value, 2),
                TextHex: NormalizeHex(TextHexBox.Text),
                FontFamily: string.IsNullOrWhiteSpace(FontFamilyBox.Text) ? null : FontFamilyBox.Text.Trim(),
                FontSize: Math.Round(FontSizeSlider.Value, 1),
                ClockVariant: isClock ? NormalizeClockVariant(ClockVariantText.Text) : null)
        };

        var idx = _items
            .Select((item, i) => (item, i))
            .FirstOrDefault(x => x.item.GroupId == current.GroupId && x.item.WidgetId == current.WidgetId)
            .i;

        if (idx >= 0 || (_items.Count > 0 && _items[0].GroupId == current.GroupId && _items[0].WidgetId == current.WidgetId))
        {
            _isSyncing = true;
            try
            {
                _items[idx] = updated;
                if (!ReferenceEquals(WidgetList.SelectedItem, updated))
                    WidgetList.SelectedItem = updated;
            }
            finally
            {
                _isSyncing = false;
            }
        }

        _onChanged(updated);
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null) return;
        _onResetGroup(Selected.GroupId);
    }

    private void PickPhotoFolder_Click(object sender, RoutedEventArgs e) =>
        _hubOptions?.OnPickPhotoFolder?.Invoke();

    private static string NormalizeClockVariant(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return ClockVariants[0];

        return ClockVariants.FirstOrDefault(v => string.Equals(v, raw.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? ClockVariants[0];
    }

    private static string? NormalizeHex(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var value = raw.Trim();
        return value.StartsWith('#') ? value : $"#{value}";
    }
}