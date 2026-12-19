using Widgets.Core.Models;

namespace Widgets.Core.Abstractions;

public interface IWidget
{
    string Id { get; }
    string Name { get; }

    void Initialize(IWidgetHost host);
    void OnThemeChanged(ThemeConfig theme);
    void OnPause();
    void OnResume();
}

public interface IWidgetHost
{
    void RequestSaveState();
    void Log(string message);
}