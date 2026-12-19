namespace Widgets.Shell.Todo;

public sealed record TodoItemModel(
    string Id,
    string Title,
    bool IsDone);