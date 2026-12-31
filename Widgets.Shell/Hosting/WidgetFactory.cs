using Widgets.Core.Abstractions;
using Widgets.Core.Models;
using Widgets.Shell.Clocking;
using Widgets.Shell.Controls;
using Widgets.Shell.Equalizer;
using Widgets.Shell.Habits;
using Widgets.Shell.MediaPlayer;
using Widgets.Shell.Notes;
using Widgets.Shell.RandomPhoto;
using Widgets.Shell.Todo;
using Widgets.Shell.Weather;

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
            "habits" or "habit" or "habit-tracker" => new HabitTrackerWidget(),
            "media" => new MediaPlayerWidget(_nowPlayingService, ownsService: false),
            "photo" or "randomphoto" => new RandomPhotoWidget(),
            "weather" => new WeatherWidget(),
            "equalizer" or "eq" => new EqualizerWidget(_nowPlayingService, ownsService: false),
            "controls" or "controls-panel" or "brightness-volume" => new ControlsWidget(),
            _ => throw new NotSupportedException($"Unknown widget kind: '{config.Kind}'")
        };

        widget.Initialize(host);
        widget.OnThemeChanged(theme);
        return widget;
    }
}