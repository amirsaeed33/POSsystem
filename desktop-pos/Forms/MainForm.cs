using System.Runtime.InteropServices;
using desktop_pos.Controls;
using desktop_pos.Helpers;
using desktop_pos.Services;

namespace desktop_pos.Forms;

public sealed class MainForm : Form
{
    private readonly AbpApiClient _apiClient;
    private readonly PermissionService _permissionService;
    private readonly Panel _topBar;
    private readonly Panel _brandBadge;
    private readonly Label _brandLabel;
    private readonly Label _pageTitleLabel;
    private readonly Panel _branchBadge;
    private readonly Label _branchLabel;
    private readonly Label _tenantLabel;
    private readonly WindowCaptionButton _minimizeButton;
    private readonly WindowCaptionButton _maximizeButton;
    private readonly WindowCaptionButton _closeButton;
    private readonly Panel _sidebar;
    private readonly NavRailButton _posButton;
    private readonly NavRailButton _productsButton;
    private readonly Panel _sidebarFooter;
    private readonly Label _inventoryCaption;
    private readonly Label _inventoryValue;
    private readonly Panel _contentHost;
    private readonly Label _statusLabel;
    private SalesForm? _salesForm;
    private ProductManagementForm? _productsForm;
    private bool _canOpenPos;
    private bool _canOpenProducts;
    private string _activePage = string.Empty;

    public MainForm()
    {
        _apiClient = new AbpApiClient();
        _permissionService = new PermissionService(_apiClient);

        _topBar = new Panel();
        _brandBadge = new Panel();
        _brandLabel = new Label();
        _pageTitleLabel = new Label();
        _branchBadge = new Panel();
        _branchLabel = new Label();
        _tenantLabel = new Label();
        _minimizeButton = new WindowCaptionButton(WindowCaptionButton.CaptionKind.Minimize);
        _maximizeButton = new WindowCaptionButton(WindowCaptionButton.CaptionKind.Maximize);
        _closeButton = new WindowCaptionButton(WindowCaptionButton.CaptionKind.Close);
        _sidebar = new Panel();
        _posButton = new NavRailButton(SessionContext.IsRestaurant ? "Dine Hub" : "POS", NavRailButton.NavIcon.Hub);
        _productsButton = new NavRailButton("Products", NavRailButton.NavIcon.Products);
        _sidebarFooter = new Panel();
        _inventoryCaption = new Label();
        _inventoryValue = new Label();
        _contentHost = new Panel();
        _statusLabel = new Label();

        InitializeForm();
        BuildLayout();
        WireEvents();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _salesForm?.Close();
        _productsForm?.Close();
        _salesForm?.Dispose();
        _productsForm?.Dispose();
        _apiClient.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _maximizeButton.RestoreMode = WindowState == FormWindowState.Maximized;
        _maximizeButton.Invalidate();
        LayoutShell();
    }

    private void InitializeForm()
    {
        Text = "SmartPos";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.None;
        MinimumSize = new Size(1100, 720);
        ClientSize = new Size(1280, 800);
        BackColor = Theme.Workspace;
        Font = Theme.BodyFont;
        DoubleBuffered = true;
        WindowState = FormWindowState.Maximized;
        MaximizeBox = true;
        MinimizeBox = true;
    }

    private void BuildLayout()
    {
        _topBar.BackColor = Theme.White;
        _topBar.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.LoginSlate200);
            e.Graphics.DrawLine(pen, 0, _topBar.Height - 1, _topBar.Width, _topBar.Height - 1);
        };
        _brandBadge.BackColor = Theme.LoginEmerald700;
        _brandBadge.Paint += BrandBadge_Paint;
        ConfigureLabel(_brandLabel, "SmartPos", new Font("Segoe UI Semibold", 12.5f, FontStyle.Bold), Theme.LoginSlate900);
        ConfigureLabel(_pageTitleLabel, SessionContext.IsRestaurant ? "Dine Hub" : "POS", new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold), Theme.LoginEmerald700);
        _branchBadge.BackColor = Theme.EmeraldSoft;
        _branchBadge.Paint += BranchBadge_Paint;
        ConfigureLabel(_branchLabel, SessionContext.BranchName ?? "No branch", new Font("Segoe UI Semibold", 9f, FontStyle.Bold), Theme.LoginEmerald900);
        ConfigureLabel(_tenantLabel, SessionContext.TenancyName ?? SessionContext.DisplayName ?? string.Empty, new Font("Segoe UI", 8f), Theme.LoginSlate500);
        _branchLabel.TextAlign = ContentAlignment.MiddleRight;
        _tenantLabel.TextAlign = ContentAlignment.MiddleRight;

        _sidebar.BackColor = Theme.White;
        _sidebar.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.LoginSlate200);
            e.Graphics.DrawLine(pen, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
        };
        _contentHost.BackColor = Theme.Workspace;

        _statusLabel.AutoSize = false;
        _statusLabel.AutoEllipsis = false;
        _statusLabel.UseMnemonic = false;
        _statusLabel.Font = Theme.BodyFont;
        _statusLabel.ForeColor = Theme.Danger;
        _statusLabel.TextAlign = ContentAlignment.MiddleCenter;
        _statusLabel.Visible = false;

        _posButton.Click += (_, _) => ShowPos();
        _productsButton.Click += (_, _) => ShowProducts();
        _minimizeButton.Click += (_, _) => WindowState = FormWindowState.Minimized;
        _maximizeButton.Click += (_, _) => ToggleMaximize();
        _closeButton.Click += (_, _) => Close();
        _topBar.MouseDown += DragWindow;
        _brandLabel.MouseDown += DragWindow;
        _pageTitleLabel.MouseDown += DragWindow;
        _topBar.DoubleClick += (_, _) => ToggleMaximize();

        _topBar.Controls.Add(_brandBadge);
        _topBar.Controls.Add(_brandLabel);
        _topBar.Controls.Add(_pageTitleLabel);
        _topBar.Controls.Add(_branchBadge);
        _branchBadge.Controls.Add(_branchLabel);
        _branchBadge.Controls.Add(_tenantLabel);
        _topBar.Controls.Add(_minimizeButton);
        _topBar.Controls.Add(_maximizeButton);
        _topBar.Controls.Add(_closeButton);
        _sidebarFooter.BackColor = Theme.White;
        _sidebarFooter.Visible = false;
        _sidebarFooter.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.LoginSlate100);
            e.Graphics.DrawLine(pen, S(8), 0, _sidebarFooter.Width - S(8), 0);
        };
        ConfigureLabel(_inventoryCaption, "INVENTORY", new Font("Segoe UI Semibold", 8f, FontStyle.Bold), Theme.LoginSlate400);
        ConfigureLabel(_inventoryValue, string.Empty, new Font("Segoe UI", 9f), Theme.LoginSlate500);
        _inventoryCaption.BackColor = Theme.White;
        _inventoryValue.BackColor = Theme.White;
        _sidebarFooter.Controls.Add(_inventoryCaption);
        _sidebarFooter.Controls.Add(_inventoryValue);

        _sidebar.Controls.Add(_posButton);
        _sidebar.Controls.Add(_productsButton);
        _sidebar.Controls.Add(_sidebarFooter);
        _contentHost.Controls.Add(_statusLabel);
        Controls.Add(_contentHost);
        Controls.Add(_sidebar);
        Controls.Add(_topBar);
        LayoutShell();
    }

    private void WireEvents()
    {
        Shown += async (_, _) =>
        {
            LayoutShell();
            await LoadShellAsync();
        };
    }

    private async Task LoadShellAsync()
    {
        try
        {
            await _permissionService.LoadAsync();
        }
        catch (Exception)
        {
            ShowStatus("Unable to load user permissions.");
        }

        _canOpenPos = PermissionService.CanOpenPos();
        _canOpenProducts = PermissionService.IsGranted(PermissionService.PagesProducts);
        LayoutShell();

        if (_canOpenPos)
        {
            ShowPos();
            return;
        }

        if (_canOpenProducts)
        {
            ShowProducts();
            return;
        }

        ShowStatus("You do not have permission to open POS or Products.");
    }

    private void ShowPos()
    {
        if (!PermissionService.CanOpenPos())
        {
            return;
        }

        _salesForm ??= CreateSalesForm();
        ShowHostedForm(_salesForm, SessionContext.IsRestaurant ? "Dine Hub" : "POS");
    }

    private void ShowProducts()
    {
        if (!PermissionService.IsGranted(PermissionService.PagesProducts))
        {
            return;
        }

        _productsForm ??= CreateProductsForm();
        ShowHostedForm(_productsForm, "Products");
    }

    private SalesForm CreateSalesForm()
    {
        var form = new SalesForm();
        form.PrepareForShell();
        _contentHost.Controls.Add(form);
        form.Show();
        return form;
    }

    private ProductManagementForm CreateProductsForm()
    {
        var form = new ProductManagementForm();
        form.PrepareForShell();
        form.CatalogCountChanged += (_, count) =>
        {
            _inventoryValue.Text = count == 1 ? "1 product" : $"{count} products";
            _sidebarFooter.Visible = true;
            LayoutSidebar();
        };
        _contentHost.Controls.Add(form);
        form.Show();
        return form;
    }

    private void ShowHostedForm(Form form, string title)
    {
        _statusLabel.Visible = false;
        _activePage = title;
        _pageTitleLabel.Text = title;
        if (_salesForm != null)
        {
            _salesForm.Visible = ReferenceEquals(form, _salesForm);
        }

        if (_productsForm != null)
        {
            _productsForm.Visible = ReferenceEquals(form, _productsForm);
        }

        form.BringToFront();
        var hubActive = string.Equals(title, "POS", StringComparison.Ordinal) || string.Equals(title, "Dine Hub", StringComparison.Ordinal);
        _posButton.Selected = hubActive;
        _productsButton.Selected = string.Equals(title, "Products", StringComparison.Ordinal);
        LayoutShell();
    }

    private void LayoutShell()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        var topHeight = S(60);
        _topBar.SetBounds(0, 0, ClientSize.Width, topHeight);
        _brandBadge.SetBounds(S(16), S(12), S(36), S(36));
        _brandLabel.SetBounds(_brandBadge.Right + S(10), S(10), S(180), S(22));
        _pageTitleLabel.SetBounds(_brandBadge.Right + S(10), S(32), S(180), S(18));

        _closeButton.SetBounds(ClientSize.Width - S(44), S(16), S(32), S(28));
        _maximizeButton.SetBounds(_closeButton.Left - S(36), S(16), S(32), S(28));
        _minimizeButton.SetBounds(_maximizeButton.Left - S(36), S(16), S(32), S(28));

        var branchWidth = S(220);
        _branchBadge.SetBounds(_minimizeButton.Left - branchWidth - S(16), S(10), branchWidth, S(40));
        _branchLabel.SetBounds(S(18), S(4), branchWidth - S(28), S(18));
        _tenantLabel.SetBounds(S(18), S(20), branchWidth - S(28), S(16));

        var sidebarWidth = S(176);
        _sidebar.SetBounds(0, topHeight, sidebarWidth, ClientSize.Height - topHeight);
        _contentHost.SetBounds(sidebarWidth, topHeight, Math.Max(320, ClientSize.Width - sidebarWidth), ClientSize.Height - topHeight);
        _statusLabel.SetBounds(S(24), S(24), Math.Max(200, _contentHost.ClientSize.Width - S(48)), S(48));

        LayoutSidebar();
        _salesForm?.PerformLayout();
        _productsForm?.PerformLayout();
    }

    private void LayoutSidebar()
    {
        var inset = S(10);
        var buttonWidth = Math.Max(S(120), _sidebar.ClientSize.Width - (inset * 2));
        var buttonHeight = S(42);
        var top = S(14);

        _posButton.Visible = _canOpenPos;
        if (_posButton.Visible)
        {
            _posButton.SetBounds(inset, top, buttonWidth, buttonHeight);
            top += buttonHeight + S(6);
        }

        _productsButton.Visible = _canOpenProducts;
        if (_productsButton.Visible)
        {
            _productsButton.SetBounds(inset, top, buttonWidth, buttonHeight);
        }

        var footerHeight = S(52);
        _sidebarFooter.SetBounds(S(8), Math.Max(S(8), _sidebar.ClientSize.Height - footerHeight - S(10)), Math.Max(S(80), _sidebar.ClientSize.Width - S(16)), footerHeight);
        _inventoryCaption.SetBounds(S(10), S(12), _sidebarFooter.Width - S(16), S(16));
        _inventoryValue.SetBounds(S(10), S(28), _sidebarFooter.Width - S(16), S(18));
    }

    private void ShowStatus(string message)
    {
        _statusLabel.Text = message;
        _statusLabel.Visible = true;
        _statusLabel.BringToFront();
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == FormWindowState.Maximized
            ? FormWindowState.Normal
            : FormWindowState.Maximized;
    }

    private void DragWindow(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || WindowState == FormWindowState.Maximized)
        {
            return;
        }

        ReleaseCapture();
        SendMessage(Handle, 0xA1, 0x2, 0);
    }

    private void BrandBadge_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Theme.White);
        using var brush = new SolidBrush(Theme.LoginEmerald700);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, brush, new Rectangle(0, 0, _brandBadge.Width - 1, _brandBadge.Height - 1), S(10));
        using var font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        TextRenderer.DrawText(
            e.Graphics,
            "SP",
            font,
            _brandBadge.ClientRectangle,
            Theme.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void BranchBadge_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var fill = new SolidBrush(Theme.EmeraldSoft);
        using var pen = new Pen(Color.FromArgb(40, Theme.LoginEmerald700));
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, new Rectangle(0, 0, _branchBadge.Width - 1, _branchBadge.Height - 1), S(12));
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, new Rectangle(0, 0, _branchBadge.Width - 1, _branchBadge.Height - 1), S(12));
        using var dot = new SolidBrush(Theme.LoginEmerald600);
        e.Graphics.FillEllipse(dot, S(10), (_branchBadge.Height - S(8)) / 2, S(8), S(8));
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
    }

    private void ConfigureLabel(Label label, string text, Font font, Color color)
    {
        label.Text = text;
        label.Font = font;
        label.ForeColor = color;
        label.AutoSize = false;
        label.AutoEllipsis = true;
        label.UseMnemonic = false;
        label.BackColor = ReferenceEquals(label, _branchLabel) || ReferenceEquals(label, _tenantLabel)
            ? Theme.EmeraldSoft
            : Theme.White;
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
}
