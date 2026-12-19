using Widgets.Core.Abstractions;
using Widgets.Core.Models;
using Widgets.Shell.Clocking;
using Widgets.Shell.Notes;
using Widgets.Shell.Todo;

namespace Widgets.Shell.Hosting;

public sealed class WidgetFactory
{
    public IWidget Create(WidgetInstanceConfig config, IWidgetHost host, ThemeConfig theme)
    {
        IWidget widget = config.Kind.Trim().ToLowerInvariant() switch
        {
            "clock" => new ClockWidget(),
            "notes" => new NotesWidget(),
            "todo" => new TodoWidget(),
            _ => throw new NotSupportedException($"Unknown widget kind: '{config.Kind}'")
        };

        widget.Initialize(host);
        widget.OnThemeChanged(theme);
        return widget;
    }
}