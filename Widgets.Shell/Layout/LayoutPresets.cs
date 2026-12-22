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

    private static IReadOnlyList<WidgetGroupLayout> BuildBentoGrid(ThemeConfig theme, Rect area)
    {
        const double margin = 16;
        const double gap = 10;

        
        double leftWidth = Math.Min(258, Math.Max(160, (area.Width - margin * 2 - gap) * 0.49));
        double rightWidth = Math.Min(260, Math.Max(160, area.Width - margin * 2 - gap - leftWidth));
        double totalWidth = leftWidth + gap + rightWidth;

        const double photoHeight = 222;
        const double mediaHeight = 139;
        const double clockHeight = 96;
        const double notesHeight = 189;

        double leftColumnHeight = photoHeight + gap + mediaHeight + gap + clockHeight; 
        double todoHeight = leftColumnHeight;

        double leftX = area.Left + margin;
        double rightX = leftX + leftWidth + gap;

        double yPhoto = area.Top + margin;
        double yMedia = yPhoto + photoHeight + gap;
        double yClock = yMedia + mediaHeight + gap;
        double yNotes = yPhoto + leftColumnHeight + gap;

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
        new(
            Id: "notes-group",
            Left: leftX,
            Top: yNotes,
            Width: totalWidth,
            Height: notesHeight,
            Theme: theme,
            Orientation: "Vertical",
            Spacing: gap,
            Widgets: [new WidgetInstanceConfig("notes-1", "notes")])
        ];
    }

    private static IReadOnlyList<WidgetGroupLayout> BuildCornerStack(ThemeConfig theme, Rect area)
    {
        const double margin = 24;
        const double gap = 16;
        double rightX = Math.Max(area.Left + margin, area.Right - 320 - margin);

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
            new(
                Id: "media-group",
                Left: rightX,
                Top: area.Top + margin,
                Width: 320,
                Height: 165,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("media-1", "media")]),
            new(
                Id: "photo-group",
                Left: rightX,
                Top: area.Top + margin + 165 + gap,
                Width: 320,
                Height: 260,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: 0,
                Widgets: [new WidgetInstanceConfig("photo-1", "photo")])
        ];
    }

    private static IReadOnlyList<WidgetGroupLayout> BuildMediaFocus(ThemeConfig theme, Rect area)
    {
        const double margin = 24;
        const double gap = 16;
        double panelWidth = Math.Clamp(area.Width * 0.24, 300, 420);
        double photoHeight = Math.Clamp(area.Height * 0.48, 280, 520);
        double rightX = Math.Max(area.Left + margin, area.Right - panelWidth - margin);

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
                Top: area.Top + margin + photoHeight + gap,
                Width: panelWidth,
                Height: 170,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("media-1", "media")]),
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
                Top: area.Top + margin + 130 + gap + 180 + gap,
                Width: 260,
                Height: 220,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("todo-1", "todo")])
        ];
    }

    private static IReadOnlyList<WidgetGroupLayout> BuildProductivityDock(ThemeConfig theme, Rect area)
    {
        const double margin = 24;
        const double gap = 16;
        double todoHeight = Math.Max(260, area.Height - margin * 2 - 125 - gap);
        double rightX = Math.Max(area.Left + margin + 620, area.Right - 300 - margin);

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
                Top: area.Top + margin + 165 + gap,
                Width: 300,
                Height: 220,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: 0,
                Widgets: [new WidgetInstanceConfig("photo-1", "photo")])
        ];
    }

    private static IReadOnlyList<WidgetGroupLayout> BuildMinimalHud(ThemeConfig theme, Rect area)
    {
        const double margin = 24;
        const double gap = 16;
        double rightX = Math.Max(area.Left + margin, area.Right - 240 - margin);
        double bottomY = Math.Max(area.Top + margin, area.Bottom - 150 - margin);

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
                Top: area.Top + margin + 115 + gap + 160 + gap,
                Width: 240,
                Height: 190,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: gap,
                Widgets: [new WidgetInstanceConfig("todo-1", "todo")]),
            new(
                Id: "photo-group",
                Left: area.Left + margin,
                Top: area.Top + margin,
                Width: 240,
                Height: 180,
                Theme: theme,
                Orientation: "Vertical",
                Spacing: 0,
                Widgets: [new WidgetInstanceConfig("photo-1", "photo")])
        ];
    }
}