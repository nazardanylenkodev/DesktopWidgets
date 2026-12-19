namespace Widgets.Core.Models;

public sealed record WidgetGroupLayout(
    string Id,
    double Left,
    double Top,
    double Width,
    double Height,
    ThemeConfig Theme,
    string Orientation = "Vertical",
    double Spacing = 12,
    IReadOnlyList<WidgetInstanceConfig>? Widgets = null);

public sealed record ShellLayoutState(
    IReadOnlyList<WidgetGroupLayout> Groups)
{
    public static ShellLayoutState Default => new(
        [
            new WidgetGroupLayout(
                Id: "clock-group",
                Left: 32,
                Top: 32,
                Width: 260,
                Height: 130,
                Theme: new ThemeConfig(
                    Name: "Dark Glass",
                    BackgroundHex: "#1E1E24",
                    AccentHex: "#7C5CFF",
                    TextPrimaryHex: "#F4F4F8",
                    BackgroundOpacity: 0.72,
                    CornerRadius: 16,
                    BackdropMode: "None"),
                Orientation: "Vertical",
                Spacing: 12,
                Widgets: [new WidgetInstanceConfig("clock-1", "clock")]),

            new WidgetGroupLayout(
                Id: "notes-group",
                Left: 32,
                Top: 180,
                Width: 260,
                Height: 200,
                Theme: new ThemeConfig(
                    Name: "Dark Glass",
                    BackgroundHex: "#1E1E24",
                    AccentHex: "#7C5CFF",
                    TextPrimaryHex: "#F4F4F8",
                    BackgroundOpacity: 0.72,
                    CornerRadius: 16,
                    BackdropMode: "None"),
                Orientation: "Vertical",
                Spacing: 12,
                Widgets: [new WidgetInstanceConfig("notes-1", "notes")]),

            new WidgetGroupLayout(
                Id: "todo-group",
                Left: 316,
                Top: 32,
                Width: 280,
                Height: 260,
                Theme: new ThemeConfig(
                    Name: "Dark Glass",
                    BackgroundHex: "#1E1E24",
                    AccentHex: "#7C5CFF",
                    TextPrimaryHex: "#F4F4F8",
                    BackgroundOpacity: 0.72,
                    CornerRadius: 16,
                    BackdropMode: "None"),
                Orientation: "Vertical",
                Spacing: 12,
                Widgets: [new WidgetInstanceConfig("todo-1", "todo")])
        ]);
}