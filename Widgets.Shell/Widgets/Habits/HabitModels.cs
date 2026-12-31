using System.Windows.Media;

namespace Widgets.Shell.Habits;

public sealed class HabitItemModel
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public DateOnly CreatedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public List<string> CompletedDates { get; set; } = [];
}

public sealed record HabitRowViewModel(
    string Id,
    string Title,
    bool IsSelected,
    bool IsCompletedToday,
    int CompletionPercent,
    int CurrentStreak,
    int CompletedCount,
    int TotalDays);

public sealed record HabitDayCellModel(
    DateOnly? Date,
    string DayText,
    bool IsCompleted,
    bool IsToday,
    bool IsFuture,
    System.Windows.Media.Brush CellBackground,
    System.Windows.Media.Brush CellBorder,
    System.Windows.Media.Brush TextBrush);