using Widgets.Core.Abstractions;
using Widgets.Core.Models;
using Widgets.Shell.Clocking;
using Widgets.Shell.Notes;
using Widgets.Shell.Todo;
using Widgets.Shell.MediaPlayer;
using Widgets.Shell.RandomPhoto;

namespace Widgets.Shell.Hosting;

public sealed class WidgetFactory
{
    private readonly NowPlayingService? _nowPlayingService;

    public WidgetFactory(NowPlayingService? nowPlayingService = null)
    {
        _nowPlayingService = nowPlayingService;
    }

    public IWidget Create(WidgetInstanceConfig config, IWidgetHost host, ThemeConfig theme)
    {
        IWidget widget = config.Kind.Trim().ToLowerInvariant() switch
        {
            "clock" => new ClockWidget(),
            "notes" => new NotesWidget(),
            "todo" => new TodoWidget(),
            "media" => new MediaPlayerWidget(_nowPlayingService, ownsService: false),
            "photo" => new RandomPhotoWidget(),
            _ => throw new NotSupportedException($"Unknown widget kind: '{config.Kind}'")
        };

        widget.Initialize(host);
        widget.OnThemeChanged(theme);
        return widget;
    }
}