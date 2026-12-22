using System.Windows.Media;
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

    public static readonly ThemeConfig OledStealth = new(
        Name: "OLED Stealth",
        BackgroundHex: "#0B0C10",
        AccentHex: "#E2E8F0",
        TextPrimaryHex: "#F8FAFC",
        BackgroundOpacity: 0.88,
        CornerRadius: 14,
        BackdropMode: "None");

    public static readonly ThemeConfig AuroraNeon = new(
        Name: "Aurora Neon",
        BackgroundHex: "#121326",
        AccentHex: "#00F5D4",
        TextPrimaryHex: "#F5F7FF",
        BackgroundOpacity: 0.68,
        CornerRadius: 20,
        BackdropMode: "None");

    public static readonly ThemeConfig WarmAmber = new(
        Name: "Warm Amber",
        BackgroundHex: "#241D17",
        AccentHex: "#F59E0B",
        TextPrimaryHex: "#FDF6EC",
        BackgroundOpacity: 0.76,
        CornerRadius: 16,
        BackdropMode: "None");

    public static readonly ThemeConfig NordicFrost = new(
        Name: "Nordic Frost",
        BackgroundHex: "#E9F0F6",
        AccentHex: "#0284C7",
        TextPrimaryHex: "#0F172A",
        BackgroundOpacity: 0.82,
        CornerRadius: 12,
        BackdropMode: "None");

    public static IReadOnlyList<ThemeConfig> All { get; } =
    [
        DarkGlass,
        LiquidGlass,
        Responsive,
        OledStealth,
        AuroraNeon,
        WarmAmber,
        NordicFrost
    ];

    public static ThemeConfig Resolve(ThemeConfig? current)
    {
        if (current is null)
            return DarkGlass;

        var match = All.FirstOrDefault(t =>
            string.Equals(t.Name, current.Name, StringComparison.OrdinalIgnoreCase));

        
        return match ?? DarkGlass;
    }

    public static bool IsLightTheme(ThemeConfig theme)
    {
        var color = TryParseColor(theme.BackgroundHex, Color.FromRgb(0x1E, 0x1E, 0x24));
        
        double luminance = (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255.0;
        return luminance > 0.55;
    }

    public static Color TryParseColor(string? hex, Color fallback)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex) &&
                ColorConverter.ConvertFromString(hex) is Color color)
            {
                return color;
            }
        }
        catch
        {
            
        }

        return fallback;
    }
}