using System.Drawing;
using System.Windows.Forms;

namespace Widgets.Shell.Tray;

public sealed record TrayGroupItem(string Id, string Title, bool IsVisible);

public sealed class TrayIconController : IDisposable
{
    private static readonly string[] AvailableThemes =
    [
        "Dark Glass",
        "Liquid Glass",
        "Responsive"
    ];

    private readonly NotifyIcon _notifyIcon;
    private readonly Func<bool> _isManuallyPaused;
    private readonly Action _onTogglePause;
    private readonly Action _onResetPosition;
    private readonly Action<string, bool> _onToggleGroupVisibility;
    private readonly Action<bool> _onSetAllGroupsVisibility;
    private readonly Action<string> _onSelectTheme;
    private readonly Action _onExit;
    private readonly Action? _onRefreshPhoto;
    private readonly Action? _onPickPhotoFolder;

    private readonly ToolStripMenuItem _pauseItem;
    private readonly ToolStripMenuItem _widgetsMenu;
    private readonly ToolStripMenuItem _photoMenu;
    private readonly ToolStripMenuItem _refreshPhotoItem;
    private readonly ToolStripMenuItem _pickPhotoFolderItem;
    private readonly ToolStripMenuItem _themeMenu;
    private readonly List<ToolStripMenuItem> _themeItems = [];

    private bool _isBuildingMenu;
    private bool _disposed;

    public TrayIconController(
        string tooltip,
        IReadOnlyList<TrayGroupItem> groups,
        string activeThemeName,
        Func<bool> isManuallyPaused,
        Action onTogglePause,
        Action onResetPosition,
        Action<string, bool> onToggleGroupVisibility,
        Action<bool> onSetAllGroupsVisibility,
        Action<string> onSelectTheme,
        Action onExit,
        Action? onRefreshPhoto = null,
        Action? onPickPhotoFolder = null)
    {
        _isManuallyPaused = isManuallyPaused;
        _onTogglePause = onTogglePause;
        _onResetPosition = onResetPosition;
        _onToggleGroupVisibility = onToggleGroupVisibility;
        _onSetAllGroupsVisibility = onSetAllGroupsVisibility;
        _onSelectTheme = onSelectTheme;
        _onExit = onExit;
        _onRefreshPhoto = onRefreshPhoto;
        _onPickPhotoFolder = onPickPhotoFolder;

        var menu = new ContextMenuStrip();

        _widgetsMenu = new ToolStripMenuItem("Віджети");
        menu.Items.Add(_widgetsMenu);

        _photoMenu = new ToolStripMenuItem("Фото");
        _refreshPhotoItem = new ToolStripMenuItem("Оновити фото", null, (_, _) => _onRefreshPhoto?.Invoke())
        {
            Enabled = _onRefreshPhoto is not null
        };
        _pickPhotoFolderItem = new ToolStripMenuItem("Обрати папку...", null, (_, _) => _onPickPhotoFolder?.Invoke())
        {
            Enabled = _onPickPhotoFolder is not null
        };
        _photoMenu.DropDownItems.Add(_refreshPhotoItem);
        _photoMenu.DropDownItems.Add(_pickPhotoFolderItem);
        menu.Items.Add(_photoMenu);

        _themeMenu = new ToolStripMenuItem("Тема");
        foreach (var themeName in AvailableThemes)
        {
            var themeItem = new ToolStripMenuItem(themeName)
            {
                Tag = themeName
            };

            themeItem.Click += (_, _) =>
            {
                if (_isBuildingMenu || themeItem.Tag is not string name)
                    return;

                UpdateActiveTheme(name);
                _onSelectTheme(name);
            };

            _themeItems.Add(themeItem);
            _themeMenu.DropDownItems.Add(themeItem);
        }
        menu.Items.Add(_themeMenu);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Показати всі", null, (_, _) => _onSetAllGroupsVisibility(true));
        menu.Items.Add("Сховати всі", null, (_, _) => _onSetAllGroupsVisibility(false));
        menu.Items.Add("Скинути позиції", null, (_, _) => _onResetPosition());

        menu.Items.Add(new ToolStripSeparator());

        _pauseItem = new ToolStripMenuItem("Пауза")
        {
            CheckOnClick = true,
            Checked = _isManuallyPaused()
        };
        _pauseItem.CheckedChanged += (_, _) =>
        {
            if (_isBuildingMenu) return;
            _onTogglePause();
        };
        menu.Items.Add(_pauseItem);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Вихід", null, (_, _) => _onExit());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = TruncateTooltip(tooltip),
            ContextMenuStrip = menu,
            Visible = true
        };

        UpdateGroups(groups);
        UpdateActiveTheme(activeThemeName);
    }

    public void UpdatePhotoActionsAvailability(bool hasPhotoWidget)
    {
        if (_disposed) return;

        bool enabled = hasPhotoWidget && _onRefreshPhoto is not null && _onPickPhotoFolder is not null;
        _refreshPhotoItem.Enabled = hasPhotoWidget && _onRefreshPhoto is not null;
        _pickPhotoFolderItem.Enabled = hasPhotoWidget && _onPickPhotoFolder is not null;
        _photoMenu.Enabled = enabled || _refreshPhotoItem.Enabled || _pickPhotoFolderItem.Enabled;
    }

    public void UpdateGroups(IReadOnlyList<TrayGroupItem> groups)
    {
        if (_disposed) return;

        _isBuildingMenu = true;
        try
        {
            _widgetsMenu.DropDownItems.Clear();

            foreach (var group in groups)
            {
                var item = new ToolStripMenuItem(group.Title)
                {
                    Checked = group.IsVisible,
                    CheckOnClick = true,
                    Tag = group.Id
                };

                item.CheckedChanged += (_, _) =>
                {
                    if (_isBuildingMenu || item.Tag is not string id)
                        return;

                    _onToggleGroupVisibility(id, item.Checked);
                };

                _widgetsMenu.DropDownItems.Add(item);
            }

            _pauseItem.Checked = _isManuallyPaused();
        }
        finally
        {
            _isBuildingMenu = false;
        }
    }

    public void UpdateActiveTheme(string themeName)
    {
        if (_disposed) return;

        _isBuildingMenu = true;
        try
        {
            foreach (var item in _themeItems)
            {
                var itemName = item.Tag as string ?? item.Text ?? string.Empty;
                item.Checked = string.Equals(itemName, themeName, StringComparison.OrdinalIgnoreCase);
            }
        }
        finally
        {
            _isBuildingMenu = false;
        }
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