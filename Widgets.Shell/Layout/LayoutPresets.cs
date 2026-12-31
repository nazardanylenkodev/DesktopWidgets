using System.Windows;
using Widgets.Core.Models;

namespace Widgets.Shell.Layout;

public sealed record LayoutPresetDefinition(
    string Id,
    string Name,
    Func<ThemeConfig, Rect, IReadOnlyList<WidgetGroupLayout>> Factory);

public static class LayoutPresets
{
    public static IReadOnlyList<LayoutPresetDefinition> All { get; } =
    [
        new("bento-grid", "Bento Grid", BuildBentoGrid),
        new("corner-stack", "Corner Stack", BuildCornerStack),
        new("media-focus", "Media Focus", BuildMediaFocus),
        new("productivity", "Productivity Dock", BuildProductivityDock),
        new("minimal", "Minimal HUD", BuildMinimalHud)
    ];

    public static LayoutPresetDefinition Resolve(string? idOrName)
    {
        if (string.IsNullOrWhiteSpace(idOrName))
            return All[0];

        return All.FirstOrDefault(p =>
                   string.Equals(p.Id, idOrName, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(p.Name, idOrName, StringComparison.OrdinalIgnoreCase))
               ?? All[0];
    }

    private static WidgetGroupLayout CreateControlsGroup(
        ThemeConfig theme,
        double left,
        double top,
        double width = 185,
        double height = 175,
        double spacing = 12) =>
        new(
            Id: "controls-group",
            Left: left,
            Top: top,
            Width: width,
            Height: height,
            Theme: theme,
            Orientation: "Horizontal",
            Spacing: spacing,
            Widgets: [new WidgetInstanceConfig("controls-1", "controls")]);

    private static WidgetGroupLayout CreateWeatherGroup(
        ThemeConfig theme,
        double left,
        double top,
        double width = 260,
        double height = 112,
        double spacing = 12) =>
        new(
            Id: "weather-group",
            Left: left,
            Top: top,
            Width: width,
            Height: height,
            Theme: theme,
            Orientation: "Vertical",
            Spacing: spacing,
            Widgets: [new WidgetInstanceConfig("weather-1", "weather")]);

    private static WidgetGroupLayout CreateEqualizerGroup(
        ThemeConfig theme,
        double left,
        double top,
        double width = 260,
        double height = 104,
        double spacing = 8) =>
        new(
            Id: "equalizer-group",
            Left: left,
            Top: top,
            Width: width,
            Height: height,
            Theme: theme,
            Orientation: "Vertical",
            Spacing: spacing,
            Widgets: [new WidgetInstanceConfig("equalizer-1", "equalizer")]);

    private static WidgetGroupLayout CreateHabitsGroup(
        ThemeConfig theme,
        double left,
        double top,
        double width = 320,
        double height = 540,
        double spacing = 10) =>
        new(
            Id: "habits-group",
            Left: left,
            Top: top,
            Width: width,
            Height: height,
            Theme: theme,
            Orientation: "Vertical",
            Spacing: spacing,
            Widgets: [new WidgetInstanceConfig("habits-1", "habits")]);

    private static IReadOnlyList<WidgetGroupLayout> BuildBentoGrid(ThemeConfig theme, Rect area)
    {
        const double margin = 16;
        const double gap = 10;

        double leftWidth = Math.Min(258, Math.Max(160, (area.Width - margin * 2 - gap) * 0.49));
        double rightWidth = Math.Min(260, Math.Max(160, area.Width - margin * 2 - gap - leftWidth));
        double totalWidth = leftWidth + gap + rightWidth;

        const double photoHeight = 222;
        const double mediaHeight = 139;
        const double equalizerHeight = 104;
        const double clockHeight = 96;
        const double notesHeight = 189;
        const double controlsHeight = 175;
        const double weatherHeight = 112;

        double leftColumnHeight = photoHeight + gap + mediaHeight + gap + clockHeight;
        double todoHeight = leftColumnHeight;

        double leftX = area.Left + margin;
        double rightX = leftX + leftWidth + gap;
        double habitsX = rightX + rightWidth + gap;

        double yPhoto = area.Top + margin;
        double yMedia = yPhoto + photoHeight + gap;
        double yClock = yMedia + mediaHeight + gap;
        double yNotes = yPhoto + leftColumnHeight + gap;
        double yControls = yNotes + notesHeight + gap;
        double yWeather = yControls + controlsHeight + gap;
        double yEqualizer = yWeather + weatherHeight + gap;

        return
        [
            new(
                Id: "photo-group",
                Left: leftX,
                Top: yPhoto,
                Width: leftWidth,
                Height: photoHeight,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: 0,
                Widgets: [new WidgetInstanceConfig("photo-1", "photo")]),
            new(
                Id: "media-group",
                Left: leftX,
                Top: yMedia,
                Width: leftWidth,
                Height: mediaHeight,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("media-1", "media")]),
            new(
                Id: "clock-group",
                Left: leftX,
                Top: yClock,
                Width: leftWidth,
                Height: clockHeight,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("clock-1", "clock")]),
            new(
                Id: "todo-group",
                Left: rightX,
                Top: yPhoto,
                Width: rightWidth,
                Height: todoHeight,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("todo-1", "todo")]),
            CreateHabitsGroup(theme, habitsX, yPhoto, width: 320, height: 540, spacing: gap),
            new(
                Id: "notes-group",
                Left: leftX,
                Top: yNotes,
                Width: totalWidth,
                Height: notesHeight,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("notes-1", "notes")]),
            CreateControlsGroup(theme, leftX, yControls, width: 185, height: controlsHeight, spacing: gap),
            CreateWeatherGroup(theme, leftX, yWeather, width: totalWidth, height: weatherHeight, spacing: gap),
            CreateEqualizerGroup(theme, leftX, yEqualizer, width: totalWidth, height: equalizerHeight, spacing: gap)
        ];
    }

    private static IReadOnlyList<WidgetGroupLayout> BuildCornerStack(ThemeConfig theme, Rect area)
    {
        const double margin = 24;
        const double gap = 16;
        double rightX = Math.Max(area.Left + margin, area.Right - 320 - margin);
        double mediaTop = area.Top + margin;
        double photoTop = mediaTop + 165 + gap;
        double equalizerTop = photoTop + 260 + gap;
        double controlsTop = equalizerTop + 104 + gap;
        double habitsX = area.Left + margin + 260 + gap + 300 + gap;

        return
        [
            new(
                Id: "clock-group",
                Left: area.Left + margin,
                Top: area.Top + margin,
                Width: 260,
                Height: 130,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("clock-1", "clock")]),
            new(
                Id: "notes-group",
                Left: area.Left + margin,
                Top: area.Top + margin + 130 + gap,
                Width: 260,
                Height: 220,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("notes-1", "notes")]),
            new(
                Id: "todo-group",
                Left: area.Left + margin + 260 + gap,
                Top: area.Top + margin,
                Width: 300,
                Height: 366,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("todo-1", "todo")]),
            CreateWeatherGroup(
                theme,
                left: area.Left + margin + 260 + gap,
                top: area.Top + margin + 366 + gap,
                width: 300,
                height: 112,
                spacing: gap),
            CreateHabitsGroup(theme, habitsX, area.Top + margin, width: 320, height: 540, spacing: gap),
            new(
                Id: "media-group",
                Left: rightX,
                Top: mediaTop,
                Width: 320,
                Height: 165,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("media-1", "media")]),
            new(
                Id: "photo-group",
                Left: rightX,
                Top: photoTop,
                Width: 320,
                Height: 260,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: 0,
                Widgets: [new WidgetInstanceConfig("photo-1", "photo")]),
            CreateEqualizerGroup(theme, rightX, equalizerTop, width: 320, height: 104, spacing: gap),
            CreateControlsGroup(theme, rightX, controlsTop)
        ];
    }

    private static IReadOnlyList<WidgetGroupLayout> BuildMediaFocus(ThemeConfig theme, Rect area)
    {
        const double margin = 24;
        const double gap = 16;
        double panelWidth = Math.Clamp(area.Width * 0.24, 300, 420);
        double photoHeight = Math.Clamp(area.Height * 0.48, 280, 520);
        double rightX = Math.Max(area.Left + margin, area.Right - panelWidth - margin);
        double leftTodoTop = area.Top + margin + 130 + gap + 180 + gap;
        double mediaTop = area.Top + margin + photoHeight + gap;
        double equalizerTop = mediaTop + 170 + gap;
        double controlsTop = equalizerTop + 104 + gap;
        double habitsX = area.Left + margin + 260 + gap;

        return
        [
            new(
                Id: "photo-group",
                Left: rightX,
                Top: area.Top + margin,
                Width: panelWidth,
                Height: photoHeight,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: 0,
                Widgets: [new WidgetInstanceConfig("photo-1", "photo")]),
            new(
                Id: "media-group",
                Left: rightX,
                Top: mediaTop,
                Width: panelWidth,
                Height: 170,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("media-1", "media")]),
            CreateEqualizerGroup(theme, rightX, equalizerTop, width: panelWidth, height: 104, spacing: gap),
            new(
                Id: "clock-group",
                Left: area.Left + margin,
                Top: area.Top + margin,
                Width: 260,
                Height: 130,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("clock-1", "clock")]),
            new(
                Id: "notes-group",
                Left: area.Left + margin,
                Top: area.Top + margin + 130 + gap,
                Width: 260,
                Height: 180,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("notes-1", "notes")]),
            new(
                Id: "todo-group",
                Left: area.Left + margin,
                Top: leftTodoTop,
                Width: 260,
                Height: 220,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("todo-1", "todo")]),
            CreateWeatherGroup(
                theme,
                left: area.Left + margin,
                top: leftTodoTop + 220 + gap,
                width: 260,
                height: 112,
                spacing: gap),
            CreateHabitsGroup(theme, habitsX, area.Top + margin, width: 320, height: 540, spacing: gap),
            CreateControlsGroup(theme, rightX, controlsTop)
        ];
    }

    private static IReadOnlyList<WidgetGroupLayout> BuildProductivityDock(ThemeConfig theme, Rect area)
    {
        const double margin = 24;
        const double gap = 16;
        double todoHeight = Math.Max(260, area.Height - margin * 2 - 125 - gap);
        double rightX = Math.Max(area.Left + margin + 620, area.Right - 300 - margin);
        double photoTop = area.Top + margin + 165 + gap;
        double equalizerTop = photoTop + 220 + gap;
        double controlsTop = equalizerTop + 104 + gap;
        double habitsX = area.Left + margin + 320 + gap;
        double habitsY = area.Top + margin + 260 + gap + 112 + gap;

        return
        [
            new(
                Id: "clock-group",
                Left: area.Left + margin,
                Top: area.Top + margin,
                Width: 280,
                Height: 125,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("clock-1", "clock")]),
            new(
                Id: "todo-group",
                Left: area.Left + margin,
                Top: area.Top + margin + 125 + gap,
                Width: 320,
                Height: todoHeight,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("todo-1", "todo")]),
            new(
                Id: "notes-group",
                Left: area.Left + margin + 320 + gap,
                Top: area.Top + margin,
                Width: 280,
                Height: 260,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("notes-1", "notes")]),
            CreateWeatherGroup(
                theme,
                left: area.Left + margin + 320 + gap,
                top: area.Top + margin + 260 + gap,
                width: 280,
                height: 112,
                spacing: gap),
            CreateHabitsGroup(theme, habitsX, habitsY, width: 320, height: 540, spacing: gap),
            new(
                Id: "media-group",
                Left: rightX,
                Top: area.Top + margin,
                Width: 300,
                Height: 165,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("media-1", "media")]),
            new(
                Id: "photo-group",
                Left: rightX,
                Top: photoTop,
                Width: 300,
                Height: 220,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: 0,
                Widgets: [new WidgetInstanceConfig("photo-1", "photo")]),
            CreateEqualizerGroup(theme, rightX, equalizerTop, width: 300, height: 104, spacing: gap),
            CreateControlsGroup(theme, rightX, controlsTop)
        ];
    }

    private static IReadOnlyList<WidgetGroupLayout> BuildMinimalHud(ThemeConfig theme, Rect area)
    {
        const double margin = 24;
        const double gap = 16;
        double rightX = Math.Max(area.Left + margin, area.Right - 240 - margin);
        double bottomY = Math.Max(area.Top + margin, area.Bottom - 150 - margin);
        double rightTodoTop = area.Top + margin + 115 + gap + 160 + gap;
        double equalizerTop = Math.Max(area.Top + margin, bottomY - 104 - gap);
        double habitsX = Math.Max(area.Left + margin, rightX - 320 - gap);

        return
        [
            new(
                Id: "clock-group",
                Left: rightX,
                Top: area.Top + margin,
                Width: 240,
                Height: 115,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("clock-1", "clock")]),
            new(
                Id: "media-group",
                Left: area.Left + margin,
                Top: bottomY,
                Width: 300,
                Height: 150,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("media-1", "media")]),
            CreateEqualizerGroup(theme, area.Left + margin, equalizerTop, width: 300, height: 104, spacing: gap),
            new(
                Id: "notes-group",
                Left: rightX,
                Top: area.Top + margin + 115 + gap,
                Width: 240,
                Height: 160,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("notes-1", "notes")]),
            new(
                Id: "todo-group",
                Left: rightX,
                Top: rightTodoTop,
                Width: 240,
                Height: 190,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("todo-1", "todo")]),
            CreateWeatherGroup(
                theme,
                left: rightX,
                top: rightTodoTop + 190 + gap,
                width: 240,
                height: 112,
                spacing: gap),
            CreateHabitsGroup(theme, habitsX, area.Top + margin, width: 320, height: 540, spacing: gap),
            new(
                Id: "photo-group",
                Left: area.Left + margin,
                Top: area.Top + margin,
                Width: 240,
                Height: 180,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: 0,
                Widgets: [new WidgetInstanceConfig("photo-1", "photo")]),
            CreateControlsGroup(theme, area.Left + margin, area.Top + margin + 180 + gap)
        ];
    }
}