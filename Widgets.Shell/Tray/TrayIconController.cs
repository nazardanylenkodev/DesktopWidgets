using System.Drawing;
using System.Windows.Forms;

namespace Widgets.Shell.Tray;

public sealed record TrayGroupItem(string Id, string Title, bool IsVisible);

public sealed class TrayIconController : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Action _onOpenControls;
    private readonly Action _onExit;
    private bool _disposed;

    public TrayIconController(
        string tooltip,
        Action onOpenControls,
        Action onExit)
    {
        _onOpenControls = onOpenControls;
        _onExit = onExit;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Controls", null, (_, _) => _onOpenControls());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => _onExit());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = TruncateTooltip(tooltip),
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
                _onOpenControls();
        };
    }

    public void UpdateTooltip(string tooltip)
    {
        if (_disposed) return;
        _notifyIcon.Text = TruncateTooltip(tooltip);
    }

    private static string TruncateTooltip(string tooltip) =>
        tooltip.Length <= 63 ? tooltip : tooltip[..63];

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
    }
}