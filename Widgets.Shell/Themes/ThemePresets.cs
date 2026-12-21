using Widgets.Core.Models;

namespace Widgets.Shell.Themes;

public static class ThemePresets
{
    public static readonly ThemeConfig DarkGlass = new(
        Name: "Dark Glass",
        BackgroundHex: "#1E1E24",
        AccentHex: "#7C5CFF",
        TextPrimaryHex: "#F4F4F8",
        BackgroundOpacity: 0.72,
        CornerRadius: 16,
        BackdropMode: "None");

    public static readonly ThemeConfig LiquidGlass = new(
        Name: "Liquid Glass",
        BackgroundHex: "#2B3548",
        AccentHex: "#5CE1E6",
        TextPrimaryHex: "#F7FBFF",
        BackgroundOpacity: 0.46,
        CornerRadius: 24,
        BackdropMode: "Acrylic");

    public static readonly ThemeConfig Responsive = new(
        Name: "Responsive",
        BackgroundHex: "#171A21",
        AccentHex: "#4EA8DE",
        TextPrimaryHex: "#FFFFFF",
        BackgroundOpacity: 0.86,
        CornerRadius: 12,
        BackdropMode: "None");

    public static IReadOnlyList<ThemeConfig> All =>
        [DarkGlass, LiquidGlass, Responsive];

    public static ThemeConfig Resolve(ThemeConfig? current)
    {
        if (current is null)
            return DarkGlass;

        var match = All.FirstOrDefault(t =>
            string.Equals(t.Name, current.Name, StringComparison.OrdinalIgnoreCase));

        return match is not null ? current with { Name = match.Name } : current;
    }
}