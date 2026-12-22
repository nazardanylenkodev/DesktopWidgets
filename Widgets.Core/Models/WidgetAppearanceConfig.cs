namespace Widgets.Core.Models;

public sealed record WidgetAppearanceConfig(
    string? BackgroundHex = null,
    double? BackgroundOpacity = null,
    string? TextHex = null,
    string? FontFamily = null,
    double? FontSize = null,
    string? ClockVariant = null);

