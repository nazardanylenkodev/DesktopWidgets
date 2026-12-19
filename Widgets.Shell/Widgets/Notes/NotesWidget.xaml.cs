using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Widgets.Core.Abstractions;
using Widgets.Core.Models;

namespace Widgets.Shell.Notes;

public partial class NotesWidget : UserControl, IWidget
{
    private readonly string _notesPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DesktopWidgets",
        "notes.txt");

    private IWidgetHost? _host;
    private bool _isDirty;

    public string Id => "builtin.notes";
    public new string Name => "Notes";

    public NotesWidget()
    {
        InitializeComponent();
        NotesBox.TextChanged += (_, _) => _isDirty = true;
    }

    public void Initialize(IWidgetHost host)
    {
        _host = host;
        LoadNotes();
        _host.Log("Notes initialized");
    }

    public void OnThemeChanged(ThemeConfig theme)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.TextPrimaryHex));
        TitleText.Foreground = brush;
        NotesBox.Foreground = brush;
        NotesBox.CaretBrush = brush;
    }

    public void OnPause()
    {
        SaveNotesIfDirty();
        _host?.Log("Notes paused");
    }

    public void OnResume()
    {
        _host?.Log("Notes resumed");
    }

    private void OnNotesLostFocus(object sender, RoutedEventArgs e) => SaveNotesIfDirty();

    private void LoadNotes()
    {
        try
        {
            if (File.Exists(_notesPath))
                NotesBox.Text = File.ReadAllText(_notesPath);
            _isDirty = false;
        }
        catch (Exception ex)
        {
            _host?.Log($"Notes load failed: {ex.Message}");
        }
    }

    private void SaveNotesIfDirty()
    {
        if (!_isDirty) return;

        try
        {
            var dir = Path.GetDirectoryName(_notesPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(_notesPath, NotesBox.Text);
            _isDirty = false;
        }
        catch (Exception ex)
        {
            _host?.Log($"Notes save failed: {ex.Message}");
        }
    }
}