using System.IO;
using System.Text.Json;
using Widgets.Core.Models;

namespace Widgets.Shell.Persistence;

public sealed class LayoutStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public LayoutStore(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DesktopWidgets",
            "layout.json");
    }

    public ShellLayoutState Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return ShellLayoutState.Default;

            var json = File.ReadAllText(_filePath);
            var state = JsonSerializer.Deserialize<ShellLayoutState>(json, JsonOptions);
            return state is { Groups.Count: > 0 } ? state : ShellLayoutState.Default;
        }
        catch
        {
            return ShellLayoutState.Default;
        }
    }

    public void Save(ShellLayoutState state)
    {
        var dir = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(dir);

        var tempPath = _filePath + ".tmp";
        var json = JsonSerializer.Serialize(state, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _filePath, overwrite: true);
    }
}