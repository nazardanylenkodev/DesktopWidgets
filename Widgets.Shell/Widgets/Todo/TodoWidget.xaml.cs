using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;
using Widgets.Shell.Themes;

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
                ApplyThemePalette(_currentTheme);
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
        ApplyThemePalette(theme);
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

    private void ApplyThemePalette(ThemeConfig theme)
    {
        var palette = ThemePalette.FromTheme(theme);

        TitleText.Foreground = palette.TextPrimaryBrush;
        NewTaskBox.Foreground = palette.TextPrimaryBrush;
        NewTaskBox.CaretBrush = palette.AccentBrush;

        NewTaskBox.ApplyTemplate();
        if (NewTaskBox.Template?.FindName("InputBorder", NewTaskBox) is Border inputBorder)
        {
            inputBorder.Background = palette.InputBackgroundBrush;
            inputBorder.BorderBrush = palette.InputBorderBrush;
            inputBorder.CornerRadius = palette.InputCornerRadius;
        }
    }

    private void OnScrollViewerPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer sv || sv.ScrollableHeight <= 0)
            return;

        sv.ScrollToVerticalOffset(Math.Clamp(sv.VerticalOffset - e.Delta * 0.4, 0, sv.ScrollableHeight));
        e.Handled = true;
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
}