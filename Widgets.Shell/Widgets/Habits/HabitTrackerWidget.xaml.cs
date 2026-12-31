using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;
using Widgets.Shell.Themes;

namespace Widgets.Shell.Habits;

public partial class HabitTrackerWidget : UserControl, IWidget
{
    private const string DateFormat = "yyyy-MM-dd";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly List<HabitItemModel> _habits = [];
    private readonly ObservableCollection<HabitRowViewModel> _habitRows = [];
    private readonly ObservableCollection<HabitDayCellModel> _calendarCells = [];
    private readonly string _storagePath;

    private IWidgetHost? _host;
    private ThemeConfig _currentTheme = ThemePresets.DarkGlass;
    private ThemePalette _palette = ThemePalette.FromTheme(ThemePresets.DarkGlass);
    private string? _selectedHabitId;
    private DateOnly _displayedMonth;

    public string Id => "builtin.habits";
    public new string Name => "Habits";

    public HabitTrackerWidget()
    {
        InitializeComponent();

        HabitsList.ItemsSource = _habitRows;
        ProgressList.ItemsSource = _habitRows;
        CalendarGrid.ItemsSource = _calendarCells;

        var today = DateOnly.FromDateTime(DateTime.Today);
        _displayedMonth = new DateOnly(today.Year, today.Month, 1);

        _storagePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DesktopWidgets",
            "habits.json");

        Loaded += (_, _) =>
        {
            ApplyThemePalette(_currentTheme);
            RefreshViews();
        };
    }

    public void Initialize(IWidgetHost host)
    {
        _host = host;
        LoadHabits();
        RefreshViews();
    }

    public void OnThemeChanged(ThemeConfig theme)
    {
        _currentTheme = theme;
        ApplyThemePalette(theme);
        RefreshViews();
    }

    public void OnPause() => SaveHabits();

    public void OnResume() => RefreshViews();

    public void Dispose() => SaveHabits();

    private void ApplyThemePalette(ThemeConfig theme)
    {
        _palette = ThemePalette.FromTheme(theme);

        TitleText.Foreground = _palette.TextPrimaryBrush;
        SelectedHabitBadge.Foreground = _palette.TextSecondaryBrush;
        ProgressTitleText.Foreground = _palette.TextPrimaryBrush;
        StreakText.Foreground = _palette.TextSecondaryBrush;

        NewHabitBox.Foreground = _palette.TextPrimaryBrush;
        NewHabitBox.CaretBrush = _palette.AccentBrush;

        foreach (var card in new[] { HabitsCard, CalendarCard, ProgressCard })
        {
            card.Background = _palette.InputBackgroundBrush;
            card.BorderBrush = _palette.InputBorderBrush;
            card.CornerRadius = _palette.InputCornerRadius;
        }

        NewHabitBox.ApplyTemplate();
        if (NewHabitBox.Template?.FindName("InputBorder", NewHabitBox) is Border inputBorder)
        {
            inputBorder.Background = _palette.InputBackgroundBrush;
            inputBorder.BorderBrush = _palette.InputBorderBrush;
            inputBorder.CornerRadius = _palette.InputCornerRadius;
        }
    }

    private void OnNewHabitKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AddHabitFromInput();
            e.Handled = true;
        }
    }

    private void OnAddHabitClick(object sender, RoutedEventArgs e) => AddHabitFromInput();

    private void AddHabitFromInput()
    {
        var title = NewHabitBox.Text.Trim();
        if (string.IsNullOrEmpty(title))
            return;

        var habit = new HabitItemModel
        {
            Title = title,
            CreatedDate = DateOnly.FromDateTime(DateTime.Today)
        };

        _habits.Add(habit);
        _selectedHabitId = habit.Id;
        NewHabitBox.Clear();

        SaveHabits();
        RefreshViews();
    }

    private void OnSelectHabitClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string habitId })
        {
            _selectedHabitId = habitId;
            RefreshViews();
            e.Handled = true;
        }
    }

    private void OnToggleTodayClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string habitId })
            return;

        var habit = _habits.FirstOrDefault(h => h.Id == habitId);
        if (habit is null)
            return;

        ToggleDate(habit, DateOnly.FromDateTime(DateTime.Today));
        _selectedHabitId = habit.Id;
        SaveHabits();
        RefreshViews();
        e.Handled = true;
    }

    private void OnDeleteHabitClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string habitId })
            return;

        var habit = _habits.FirstOrDefault(h => h.Id == habitId);
        if (habit is null)
            return;

        _habits.Remove(habit);
        if (_selectedHabitId == habitId)
            _selectedHabitId = _habits.FirstOrDefault()?.Id;

        SaveHabits();
        RefreshViews();
        e.Handled = true;
    }

    private void OnPrevMonthClick(object sender, RoutedEventArgs e)
    {
        _displayedMonth = _displayedMonth.AddMonths(-1);
        RebuildCalendar();
    }

    private void OnNextMonthClick(object sender, RoutedEventArgs e)
    {
        _displayedMonth = _displayedMonth.AddMonths(1);
        RebuildCalendar();
    }

    private void OnDayCellClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: HabitDayCellModel { Date: DateOnly date } })
            return;

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (date > today)
            return;

        var selected = GetSelectedHabit();
        if (selected is null)
            return;

        ToggleDate(selected, date);
        SaveHabits();
        RefreshViews();
    }

    private void OnScrollViewerPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer sv || sv.ScrollableHeight <= 0)
            return;

        sv.ScrollToVerticalOffset(Math.Clamp(sv.VerticalOffset - e.Delta * 0.4, 0, sv.ScrollableHeight));
        e.Handled = true;
    }

    private static void ToggleDate(HabitItemModel habit, DateOnly date)
    {
        var key = date.ToString(DateFormat);
        if (!habit.CompletedDates.Remove(key))
            habit.CompletedDates.Add(key);

        if (date < habit.CreatedDate)
            habit.CreatedDate = date;
    }

    private HabitItemModel? GetSelectedHabit()
    {
        if (_habits.Count == 0)
            return null;

        var selected = _habits.FirstOrDefault(h => h.Id == _selectedHabitId);
        if (selected is null)
        {
            selected = _habits[0];
            _selectedHabitId = selected.Id;
        }
        return selected;
    }

    private void RefreshViews()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var selected = GetSelectedHabit();

        var ordered = _habits
            .Select(h =>
            {
                var stats = ComputeStats(h, today);
                return new HabitRowViewModel(
                    Id: h.Id,
                    Title: h.Title,
                    IsSelected: selected?.Id == h.Id,
                    IsCompletedToday: h.CompletedDates.Contains(today.ToString(DateFormat)),
                    CompletionPercent: stats.Percent,
                    CurrentStreak: stats.Streak,
                    CompletedCount: stats.CompletedDays,
                    TotalDays: stats.TotalDays);
            })
            .OrderByDescending(r => r.CompletionPercent)
            .ThenBy(r => r.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        _habitRows.Clear();
        foreach (var row in ordered)
            _habitRows.Add(row);

        SelectedHabitBadge.Text = selected is null ? string.Empty : $"Focus: {selected.Title}";
        RebuildCalendar();
    }

    private void RebuildCalendar()
    {
        var culture = CultureInfo.GetCultureInfo("uk-UA");
        MonthTitleText.Text = culture.TextInfo.ToTitleCase(
            _displayedMonth.ToString("MMMM yyyy", culture));

        var today = DateOnly.FromDateTime(DateTime.Today);
        var selected = GetSelectedHabit();
        var completedSet = selected?.CompletedDates.ToHashSet() ?? [];

        int daysInMonth = DateTime.DaysInMonth(_displayedMonth.Year, _displayedMonth.Month);
        int startOffset = ((int)_displayedMonth.DayOfWeek + 6) % 7;

        _calendarCells.Clear();

        for (int i = 0; i < startOffset; i++)
        {
            _calendarCells.Add(new HabitDayCellModel(
                null, string.Empty, false, false, false,
                System.Windows.Media.Brushes.Transparent,
                System.Windows.Media.Brushes.Transparent,
                System.Windows.Media.Brushes.Transparent));
        }

        for (int day = 1; day <= daysInMonth; day++)
        {
            var date = new DateOnly(_displayedMonth.Year, _displayedMonth.Month, day);
            bool isDone = completedSet.Contains(date.ToString(DateFormat));
            bool isToday = date == today;
            bool isFuture = date > today;

            System.Windows.Media.Brush bg = isDone
                ? _palette.AccentBrush
                : isFuture
                    ? System.Windows.Media.Brushes.Transparent
                    : _palette.InputBackgroundBrush;

            System.Windows.Media.Brush border = isToday
                ? _palette.TextPrimaryBrush
                : _palette.InputBorderBrush;

            System.Windows.Media.Brush fg = isDone
                ? System.Windows.Media.Brushes.White
                : isFuture
                    ? _palette.TextSecondaryBrush
                    : _palette.TextPrimaryBrush;

            _calendarCells.Add(new HabitDayCellModel(
                date, day.ToString(), isDone, isToday, isFuture, bg, border, fg));
        }

        if (selected is null)
        {
            StreakText.Text = "Додай першу звичку, щоб вести календар.";
        }
        else
        {
            var stats = ComputeStats(selected, today);
            StreakText.Text = $"Поточна серія: {stats.Streak} дн. · Усього: {stats.CompletedDays}/{stats.TotalDays} ({stats.Percent}%)";
        }
    }

    private static (int CompletedDays, int TotalDays, int Percent, int Streak) ComputeStats(
        HabitItemModel habit, DateOnly today)
    {
        var start = habit.CreatedDate > today ? today : habit.CreatedDate;
        int totalDays = Math.Max(1, today.DayNumber - start.DayNumber + 1);

        var set = habit.CompletedDates.ToHashSet();
        int completedInRange = 0;
        for (var d = start; d <= today; d = d.AddDays(1))
        {
            if (set.Contains(d.ToString(DateFormat)))
                completedInRange++;
        }

        int percent = (int)Math.Round(completedInRange * 100.0 / totalDays);

        int streak = 0;
        var cursor = set.Contains(today.ToString(DateFormat)) ? today : today.AddDays(-1);
        while (cursor >= start && set.Contains(cursor.ToString(DateFormat)))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        return (completedInRange, totalDays, percent, streak);
    }

    private void LoadHabits()
    {
        try
        {
            _habits.Clear();
            if (!File.Exists(_storagePath))
                return;

            var json = File.ReadAllText(_storagePath);
            var loaded = JsonSerializer.Deserialize<List<HabitItemModel>>(json, JsonOptions);
            if (loaded is null)
                return;

            _habits.AddRange(loaded);
            _selectedHabitId = _habits.FirstOrDefault()?.Id;
        }
        catch (Exception ex)
        {
            _host?.Log($"HabitTrackerWidget load failed: {ex.Message}");
        }
    }

    private void SaveHabits()
    {
        try
        {
            var dir = Path.GetDirectoryName(_storagePath)!;
            Directory.CreateDirectory(dir);

            var tempPath = _storagePath + ".tmp";
            var json = JsonSerializer.Serialize(_habits, JsonOptions);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _storagePath, overwrite: true);
            _host?.RequestSaveState();
        }
        catch (Exception ex)
        {
            _host?.Log($"HabitTrackerWidget save failed: {ex.Message}");
        }
    }
}