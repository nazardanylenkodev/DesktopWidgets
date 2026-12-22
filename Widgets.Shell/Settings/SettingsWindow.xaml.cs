using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Widgets.Core.Models;

namespace Widgets.Shell.Settings;

public sealed record WidgetEditorItem(
    string GroupId,
    string WidgetId,
    string Kind,
    string Title,
    bool IsVisible,
    WidgetAppearanceConfig Appearance);

public partial class SettingsWindow : Window
{
    private static readonly string[] ClockVariants =
    [
        "Classic",
        "Minimal Mono",
        "Stacked Date",
        "Accent Pill",
        "Analog Wall"
    ];

    private readonly Action<WidgetEditorItem> _onChanged;
    private readonly Action<string> _onResetGroup;
    private bool _isSyncing;

    public SettingsWindow(
        IEnumerable<WidgetEditorItem> items,
        Action<WidgetEditorItem> onChanged,
        Action<string> onResetGroup)
    {
        InitializeComponent();
        _onChanged = onChanged;
        _onResetGroup = onResetGroup;

        FontFamilyBox.AddHandler(
            System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
            new TextChangedEventHandler((_, _) => PushChange()));

        WidgetList.ItemsSource = items.ToList();
        if (WidgetList.Items.Count > 0)
            WidgetList.SelectedIndex = 0;
    }

    private WidgetEditorItem? Selected => WidgetList.SelectedItem as WidgetEditorItem;

    private void WidgetList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Selected is null) return;
        _isSyncing = true;

        VisibleCheckBox.IsChecked = Selected.IsVisible;
        FontFamilyBox.Text = Selected.Appearance.FontFamily ?? "Segoe UI";
        FontSizeSlider.Value = Selected.Appearance.FontSize ?? 16;
        OpacitySlider.Value = Selected.Appearance.BackgroundOpacity ?? 0.88;
        BgHexBox.Text = Selected.Appearance.BackgroundHex ?? "#0B0C10";
        TextHexBox.Text = Selected.Appearance.TextHex ?? "#F8FAFC";

        ClockVariantText.Text = NormalizeClockVariant(Selected.Appearance.ClockVariant);
        ClockVariantPanel.Visibility = string.Equals(Selected.Kind, "clock", StringComparison.OrdinalIgnoreCase)
            ? Visibility.Visible
            : Visibility.Collapsed;

        _isSyncing = false;
    }

    private void PrevClockVariant_Click(object sender, RoutedEventArgs e) => StepClockVariant(-1);

    private void NextClockVariant_Click(object sender, RoutedEventArgs e) => StepClockVariant(1);

    private void StepClockVariant(int delta)
    {
        if (_isSyncing || Selected is null) return;

        var current = NormalizeClockVariant(ClockVariantText.Text);
        var idx = Array.FindIndex(ClockVariants, v => string.Equals(v, current, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) idx = 0;

        var nextIdx = (idx + delta + ClockVariants.Length) % ClockVariants.Length;
        ClockVariantText.Text = ClockVariants[nextIdx];
        PushChange();
    }

    private void Control_Changed(object sender, RoutedEventArgs e) => PushChange();
    private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => PushChange();
    private void Box_TextChanged(object sender, TextChangedEventArgs e) => PushChange();

    private void PushChange()
    {
        if (_isSyncing || Selected is null) return;

        var current = Selected;
        var isClock = string.Equals(current.Kind, "clock", StringComparison.OrdinalIgnoreCase);

        var updated = current with
        {
            IsVisible = VisibleCheckBox.IsChecked ?? true,
            Appearance = new WidgetAppearanceConfig(
                BackgroundHex: NormalizeHex(BgHexBox.Text),
                BackgroundOpacity: Math.Round(OpacitySlider.Value, 2),
                TextHex: NormalizeHex(TextHexBox.Text),
                FontFamily: string.IsNullOrWhiteSpace(FontFamilyBox.Text) ? null : FontFamilyBox.Text.Trim(),
                FontSize: Math.Round(FontSizeSlider.Value, 1),
                ClockVariant: isClock ? NormalizeClockVariant(ClockVariantText.Text) : null)
        };

        if (WidgetList.ItemsSource is List<WidgetEditorItem> list)
        {
            var idx = list.FindIndex(x => x.GroupId == current.GroupId && x.WidgetId == current.WidgetId);
            if (idx >= 0)
            {
                list[idx] = updated;
                _isSyncing = true;
                WidgetList.Items.Refresh();
                WidgetList.SelectedIndex = idx;
                _isSyncing = false;
            }
        }

        _onChanged(updated);
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is null) return;
        _onResetGroup(Selected.GroupId);
    }

    private static string NormalizeClockVariant(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return ClockVariants[0];

        return ClockVariants.FirstOrDefault(v => string.Equals(v, raw.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? ClockVariants[0];
    }

    private static string? NormalizeHex(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var value = raw.Trim();
        return value.StartsWith('#') ? value : $"#{value}";
    }
}