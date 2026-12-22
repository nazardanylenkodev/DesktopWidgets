using System.Windows;
using System.Windows.Media;
using Widgets.Core.Models;

namespace Widgets.Shell.Themes;

public sealed record ThemePalette(
    bool IsLight,
    Color BackgroundColor,
    Color AccentColor,
    Color TextPrimaryColor,
    SolidColorBrush BackgroundBrush,
    SolidColorBrush AccentBrush,
    SolidColorBrush TextPrimaryBrush,
    SolidColorBrush TextSecondaryBrush,
    SolidColorBrush BorderTopBrush,
    SolidColorBrush BorderMidBrush,
    SolidColorBrush BorderBottomBrush,
    SolidColorBrush InputBackgroundBrush,
    SolidColorBrush InputBorderBrush,
    SolidColorBrush InputFocusBorderBrush,
    double BorderThickness,
    Thickness CardPadding,
    CornerRadius CardCornerRadius,
    CornerRadius InputCornerRadius)
{
    public static ThemePalette FromTheme(ThemeConfig theme, bool fullBleed = false)
    {
        var resolved = ThemePresets.Resolve(theme);
        bool isLight = ThemePresets.IsLightTheme(resolved);

        var bgColor = ThemePresets.TryParseColor(
            resolved.BackgroundHex,
            isLight ? Color.FromRgb(0xE9, 0xF0, 0xF6) : Color.FromRgb(0x1E, 0x1E, 0x24));

        var accentColor = ThemePresets.TryParseColor(
            resolved.AccentHex,
            isLight ? Color.FromRgb(0x02, 0x84, 0xC7) : Color.FromRgb(0x7C, 0x5C, 0xFF));

        var textColor = ThemePresets.TryParseColor(
            resolved.TextPrimaryHex,
            isLight ? Color.FromRgb(0x0F, 0x17, 0x2A) : Color.FromRgb(0xF4, 0xF4, 0xF8));

        double opacity = Math.Clamp(resolved.BackgroundOpacity, 0.0, 1.0);
        var bgBrush = new SolidColorBrush(bgColor) { Opacity = opacity };
        bgBrush.Freeze();

        var accentBrush = CreateFrozenBrush(accentColor);
        var textBrush = CreateFrozenBrush(textColor);

        var secondaryBrush = CreateFrozenBrush(Color.FromArgb(
            isLight ? (byte)0xB8 : (byte)0xB0,
            textColor.R,
            textColor.G,
            textColor.B));

        bool isLiquidGlass = string.Equals(resolved.Name, "Liquid Glass", StringComparison.OrdinalIgnoreCase);
        bool isResponsive = string.Equals(resolved.Name, "Responsive", StringComparison.OrdinalIgnoreCase);

        Color borderTop;
        Color borderMid;
        Color borderBottom;
        double borderThickness;
        Thickness cardPadding;

        if (isLiquidGlass)
        {
            borderTop = Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF);
            borderMid = Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF);
            borderBottom = Color.FromArgb(0x78, accentColor.R, accentColor.G, accentColor.B);
            borderThickness = 1.25;
            cardPadding = fullBleed ? new Thickness(0) : new Thickness(16);
        }
        else if (isResponsive)
        {
            borderTop = isLight
                ? Color.FromArgb(0x55, 0x0F, 0x17, 0x2A)
                : Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF);
            borderMid = isLight
                ? Color.FromArgb(0x22, 0x0F, 0x17, 0x2A)
                : Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF);
            borderBottom = borderTop;
            borderThickness = 1;
            cardPadding = fullBleed ? new Thickness(0) : new Thickness(10);
        }
        else if (isLight)
        {
            borderTop = Color.FromArgb(0x70, 0xFF, 0xFF, 0xFF);
            borderMid = Color.FromArgb(0x30, 0x0F, 0x17, 0x2A);
            borderBottom = Color.FromArgb(0x50, accentColor.R, accentColor.G, accentColor.B);
            borderThickness = 1;
            cardPadding = fullBleed ? new Thickness(0) : new Thickness(14);
        }
        else
        {
            borderTop = Color.FromArgb(0x46, 0xFF, 0xFF, 0xFF);
            borderMid = Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF);
            borderBottom = Color.FromArgb(0x38, accentColor.R, accentColor.G, accentColor.B);
            borderThickness = 1;
            cardPadding = fullBleed ? new Thickness(0) : new Thickness(14);
        }

        var inputBgBrush = CreateFrozenBrush(isLight
            ? Color.FromArgb(0x66, 0xFF, 0xFF, 0xFF)
            : isLiquidGlass
                ? Color.FromArgb(0x38, 0x0E, 0x16, 0x24)
                : Color.FromArgb(0x55, 0x14, 0x14, 0x18));

        var inputBorderBrush = CreateFrozenBrush(isLight
            ? Color.FromArgb(0x33, 0x0F, 0x17, 0x2A)
            : Color.FromArgb(0x36, 0xFF, 0xFF, 0xFF));

        var inputFocusBorderBrush = CreateFrozenBrush(Color.FromArgb(
            0xCC, accentColor.R, accentColor.G, accentColor.B));

        double radius = Math.Max(0, resolved.CornerRadius);
        double inputRadius = Math.Clamp(radius * 0.62, 6, 14);

        return new ThemePalette(
            IsLight: isLight,
            BackgroundColor: bgColor,
            AccentColor: accentColor,
            TextPrimaryColor: textColor,
            BackgroundBrush: bgBrush,
            AccentBrush: accentBrush,
            TextPrimaryBrush: textBrush,
            TextSecondaryBrush: secondaryBrush,
            BorderTopBrush: CreateFrozenBrush(borderTop),
            BorderMidBrush: CreateFrozenBrush(borderMid),
            BorderBottomBrush: CreateFrozenBrush(borderBottom),
            InputBackgroundBrush: inputBgBrush,
            InputBorderBrush: inputBorderBrush,
            InputFocusBorderBrush: inputFocusBorderBrush,
            BorderThickness: borderThickness,
            CardPadding: cardPadding,
            CardCornerRadius: new CornerRadius(radius),
            InputCornerRadius: new CornerRadius(inputRadius));
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}