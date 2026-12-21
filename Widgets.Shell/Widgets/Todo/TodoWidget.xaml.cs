using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;

namespace Widgets.Shell.Todo;

public partial class TodoWidget : UserControl, IWidget
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly ObservableCollection<TodoItemModel> _items = [];
    private readonly string _storagePath;

    private IWidgetHost? _host;
    private ThemeConfig? _currentTheme;
    private bool _isPaused;
    private bool _isLoading;

    public string Id => "builtin.todo";
    public new string Name => "To-Do";

    public TodoWidget()
    {
        InitializeComponent();
        TodoList.ItemsSource = _items;

        _storagePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DesktopWidgets",
            "todos.json");

        Loaded += (_, _) =>
        {
            if (_currentTheme is not null)
                ApplyInputTheme(_currentTheme);
        };
    }

    public void Initialize(IWidgetHost host)
    {
        _host = host;
        LoadItems();
    }

    public void OnThemeChanged(ThemeConfig theme)
    {
        _currentTheme = theme;

        var textBrush = CreateBrush(theme.TextPrimaryHex, "#F4F4F8");
        var accentBrush = CreateBrush(theme.AccentHex, "#7C5CFF");

        TitleText.Foreground = textBrush;
        NewTaskBox.Foreground = textBrush;
        NewTaskBox.CaretBrush = textBrush;
        NewTaskBox.BorderBrush = accentBrush;

        ApplyInputTheme(theme);
    }

    public void OnPause()
    {
        _isPaused = true;
        SaveItems();
    }

    public void OnResume()
    {
        _isPaused = false;
    }

    public void Dispose()
    {
        SaveItems();
    }

    private void ApplyInputTheme(ThemeConfig theme)
    {
        NewTaskBox.ApplyTemplate();
        if (NewTaskBox.Template.FindName("InputBorder", NewTaskBox) is not Border inputBorder)
            return;

        double radius = Math.Clamp(theme.CornerRadius * 0.45, 4, 7);
        inputBorder.CornerRadius = new CornerRadius(radius);

        bool isLightTheme = string.Equals(theme.Name, "Responsive", StringComparison.OrdinalIgnoreCase);
        bool isLiquidGlass = string.Equals(theme.Name, "Liquid Glass", StringComparison.OrdinalIgnoreCase);

        var baseBg = CreateBrush(theme.BackgroundHex, "#1E1E24").Color;
        double bgOpacity = Math.Clamp(theme.BackgroundOpacity * 0.45, 0.14, 0.42);

        inputBorder.Background = new SolidColorBrush(
            Color.FromArgb(
                (byte)(bgOpacity * 255),
                isLightTheme ? (byte)0xFF : baseBg.R,
                isLightTheme ? (byte)0xFF : baseBg.G,
                isLightTheme ? (byte)0xFF : baseBg.B));

        var startPoint = new System.Windows.Point(0, 0);
        var endPoint = new System.Windows.Point(1, 1);

        if (isLiquidGlass)
        {
            var stops = new GradientStopCollection
            {
                new(Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF), 0.0),
                new(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF), 0.55),
                new(Color.FromArgb(0x70, 0x5C, 0xE1, 0xE6), 1.0)
            };
            inputBorder.BorderBrush = new LinearGradientBrush(stops, startPoint, endPoint);
        }
        else if (isLightTheme)
        {
            inputBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(0x45, 0x00, 0x00, 0x00));
        }
        else
        {
            var stops = new GradientStopCollection
            {
                new(Color.FromArgb(0x44, 0xFF, 0xFF, 0xFF), 0.0),
                new(Color.FromArgb(0x16, 0xFF, 0xFF, 0xFF), 0.55),
                new(Color.FromArgb(0x32, 0xFF, 0xFF, 0xFF), 1.0)
            };
            inputBorder.BorderBrush = new LinearGradientBrush(stops, startPoint, endPoint);
        }
    }

    private void OnAddClick(object sender, RoutedEventArgs e) => AddTaskFromInput();

    private void OnNewTaskKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AddTaskFromInput();
            e.Handled = true;
        }
    }

    private void AddTaskFromInput()
    {
        var title = NewTaskBox.Text.Trim();
        if (string.IsNullOrEmpty(title))
            return;

        _items.Add(new TodoItemModel(Guid.NewGuid().ToString("N"), title, false));
        NewTaskBox.Clear();
        SaveItems();
    }

    private void OnItemChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoading || _isPaused)
            return;

        SaveItems();
    }

    private void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string itemId })
            return;

        var existing = _items.FirstOrDefault(x => x.Id == itemId);
        if (existing is null)
            return;

        _items.Remove(existing);
        SaveItems();
    }

    private void LoadItems()
    {
        _isLoading = true;
        try
        {
            _items.Clear();
            if (!File.Exists(_storagePath))
                return;

            var json = File.ReadAllText(_storagePath);
            var loaded = JsonSerializer.Deserialize<List<TodoItemModel>>(json, JsonOptions);
            if (loaded is null)
                return;

            foreach (var item in loaded)
                _items.Add(item);
        }
        catch (Exception ex)
        {
            _host?.Log($"TodoWidget load failed: {ex.Message}");
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void SaveItems()
    {
        try
        {
            var dir = Path.GetDirectoryName(_storagePath)!;
            Directory.CreateDirectory(dir);

            var tempPath = _storagePath + ".tmp";
            var json = JsonSerializer.Serialize(_items.ToList(), JsonOptions);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _storagePath, overwrite: true);
            _host?.RequestSaveState();
        }
        catch (Exception ex)
        {
            _host?.Log($"TodoWidget save failed: {ex.Message}");
        }
    }

    private static SolidColorBrush CreateBrush(string? hex, string fallbackHex)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex))
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
        catch
        {
            // Fall back to default palette color.
        }

        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallbackHex));
    }
}