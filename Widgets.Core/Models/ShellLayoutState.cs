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
    IReadOnlyList<WidgetInstanceConfig>? Widgets = null,
    bool IsVisible = true);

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
                Widgets: [new WidgetInstanceConfig("todo-1", "todo")]),

            new WidgetGroupLayout(
                Id: "media-group",
                Left: 316,
                Top: 312,
                Width: 280,
                Height: 185,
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
                Widgets: [new WidgetInstanceConfig("media-1", "media")]),

            new WidgetGroupLayout(
                Id: "photo-group",
                Left: 620,
                Top: 32,
                Width: 280,
                Height: 210,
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
                Widgets: [new WidgetInstanceConfig("photo-1", "photo")]),

            new WidgetGroupLayout(
                Id: "weather-group",
                Left: 830,
                Top: 262,
                Width: 260,
                Height: 112,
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
                Widgets: [new WidgetInstanceConfig("weather-1", "weather")]),

            new WidgetGroupLayout(
                Id: "controls-group",
                Left: 620,
                Top: 262,
                Width: 190,
                Height: 185,
                Theme: new ThemeConfig(
                    Name: "Dark Glass",
                    BackgroundHex: "#1E1E24",
                    AccentHex: "#7C5CFF",
                    TextPrimaryHex: "#F4F4F8",
                    BackgroundOpacity: 0.72,
                    CornerRadius: 16,
                    BackdropMode: "None"),
                Orientation: "Horizontal",
                Spacing: 12,
                Widgets: [new WidgetInstanceConfig("controls-1", "controls")]),

            new WidgetGroupLayout(
                Id: "equalizer-group",
                Left: 620,
                Top: 460,
                Width: 280,
                Height: 96,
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
                Widgets: [new WidgetInstanceConfig("equalizer-1", "equalizer")])
        ]);
}