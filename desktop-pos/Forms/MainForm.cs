using desktop_pos.Helpers;
using desktop_pos.Services;

namespace desktop_pos.Forms;

public sealed class MainForm : Form
{
    private readonly AbpApiClient _apiClient;
    private readonly PermissionService _permissionService;
    private readonly Panel _topBar;
    private readonly Label _brandLabel;
    private readonly Label _pageTitleLabel;
    private readonly Label _userLabel;
    private readonly Label _branchLabel;
    private readonly Button _collapseButton;
    private readonly Panel _sidebar;
    private readonly Panel _contentHost;
    private readonly Label _statusLabel;
    private readonly Button _mainGroupButton;
    private readonly Button _posButton;
    private readonly Button _productsGroupButton;
    private readonly Button _productsButton;
    private SalesForm? _salesForm;
    private ProductManagementForm? _productsForm;
    private bool _sidebarCollapsed;
    private bool _mainExpanded = true;
    private bool _productsExpanded = true;
    private bool _canOpenPos;
    private bool _canOpenProducts;
    private string _activePage = string.Empty;

    public MainForm()
    {
        _apiClient = new AbpApiClient();
        _permissionService = new PermissionService(_apiClient);

        _topBar = new Panel();
        _brandLabel = new Label();
        _pageTitleLabel = new Label();
        _userLabel = new Label();
        _branchLabel = new Label();
        _collapseButton = new Button();
        _sidebar = new Panel();
        _contentHost = new Panel();
        _statusLabel = new Label();
        _mainGroupButton = CreateGroupButton("Main");
        _posButton = CreateItemButton(SessionContext.IsRestaurant ? "Dine Hub" : "POS");
        _productsGroupButton = CreateGroupButton("Products");
        _productsButton = CreateItemButton("Products");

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
        LayoutShell();
    }

    private void InitializeForm()
    {
        Text = "SmartPos";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        MinimumSize = new Size(1100, 720);
        ClientSize = new Size(1280, 800);
        BackColor = Theme.Surface;
        Font = Theme.BodyFont;
        DoubleBuffered = true;
        WindowState = FormWindowState.Maximized;
    }

    private void BuildLayout()
    {
        _topBar.BackColor = Theme.White;
        ConfigureLabel(_brandLabel, "SmartPos", Theme.HeadingFont, Theme.TextPrimary);
        ConfigureLabel(_pageTitleLabel, SessionContext.IsRestaurant ? "Dine Hub" : "POS", Theme.LabelFont, Theme.GreenButton);
        ConfigureLabel(_userLabel, SessionContext.DisplayName ?? SessionContext.UserName ?? "Signed in", Theme.BodyFont, Theme.TextMuted);
        ConfigureLabel(_branchLabel, SessionContext.BranchName ?? "No branch", Theme.LabelFont, Theme.GreenButton);
        _userLabel.TextAlign = ContentAlignment.MiddleRight;
        _branchLabel.TextAlign = ContentAlignment.MiddleRight;

        StyleGhostButton(_collapseButton, "Menu");
        _collapseButton.Click += (_, _) =>
        {
            _sidebarCollapsed = !_sidebarCollapsed;
            LayoutShell();
        };

        _sidebar.BackColor = Theme.White;
        _sidebar.Padding = new Padding(12);
        _contentHost.BackColor = Theme.Surface;

        _statusLabel.AutoSize = false;
        _statusLabel.AutoEllipsis = false;
        _statusLabel.UseMnemonic = false;
        _statusLabel.Font = Theme.BodyFont;
        _statusLabel.ForeColor = Theme.Danger;
        _statusLabel.TextAlign = ContentAlignment.MiddleCenter;
        _statusLabel.Visible = false;

        _mainGroupButton.Click += (_, _) =>
        {
            _mainExpanded = !_mainExpanded;
            LayoutShell();
        };
        _productsGroupButton.Click += (_, _) =>
        {
            _productsExpanded = !_productsExpanded;
            LayoutShell();
        };
        _posButton.Click += (_, _) => ShowPos();
        _productsButton.Click += (_, _) => ShowProducts();

        _topBar.Controls.Add(_collapseButton);
        _topBar.Controls.Add(_brandLabel);
        _topBar.Controls.Add(_pageTitleLabel);
        _topBar.Controls.Add(_userLabel);
        _topBar.Controls.Add(_branchLabel);
        _sidebar.Controls.Add(_mainGroupButton);
        _sidebar.Controls.Add(_posButton);
        _sidebar.Controls.Add(_productsGroupButton);
        _sidebar.Controls.Add(_productsButton);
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
        StyleItem(_posButton, string.Equals(title, "POS", StringComparison.Ordinal) || string.Equals(title, "Dine Hub", StringComparison.Ordinal));
        StyleItem(_productsButton, string.Equals(title, "Products", StringComparison.Ordinal));
        LayoutShell();
    }

    private void LayoutShell()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        var topHeight = 72;
        _topBar.SetBounds(0, 0, ClientSize.Width, topHeight);
        _collapseButton.SetBounds(16, 16, 84, 40);
        var brandWidth = Math.Max(180, TextRenderer.MeasureText(_brandLabel.Text, _brandLabel.Font).Width + 24);
        _brandLabel.SetBounds(_collapseButton.Right + 12, 8, brandWidth, 36);
        _pageTitleLabel.SetBounds(_collapseButton.Right + 12, 42, Math.Max(brandWidth, 140), 22);

        var sideWidth = Math.Min(360, Math.Max(220, ClientSize.Width / 4));
        _branchLabel.SetBounds(ClientSize.Width - sideWidth - 20, 10, sideWidth, 26);
        _userLabel.SetBounds(ClientSize.Width - sideWidth - 20, 38, sideWidth, 24);

        var sidebarWidth = _sidebarCollapsed ? 120 : 248;
        _sidebar.SetBounds(0, topHeight, sidebarWidth, ClientSize.Height - topHeight);
        _contentHost.SetBounds(sidebarWidth, topHeight, Math.Max(320, ClientSize.Width - sidebarWidth), ClientSize.Height - topHeight);
        _statusLabel.SetBounds(24, 24, Math.Max(200, _contentHost.ClientSize.Width - 48), 48);

        LayoutSidebar();
        _salesForm?.PerformLayout();
        _productsForm?.PerformLayout();
    }

    private void LayoutSidebar()
    {
        var width = Math.Max(60, _sidebar.ClientSize.Width - 24);
        var top = 16;
        _collapseButton.Text = _sidebarCollapsed ? "Open" : "Menu";

        _mainGroupButton.Visible = _canOpenPos && !_sidebarCollapsed;
        if (_mainGroupButton.Visible)
        {
            _mainGroupButton.SetBounds(12, top, width, 28);
            top += 32;
        }

        _posButton.Visible = _canOpenPos && (_sidebarCollapsed || _mainExpanded);
        if (_posButton.Visible)
        {
            _posButton.Text = _sidebarCollapsed
                ? (SessionContext.IsRestaurant ? "Hub" : "POS")
                : (SessionContext.IsRestaurant ? "Dine Hub" : "POS");
            StyleSidebarItem(_posButton);
            _posButton.SetBounds(12, top, width, 40);
            top += 48;
        }

        _productsGroupButton.Visible = _canOpenProducts && !_sidebarCollapsed;
        if (_productsGroupButton.Visible)
        {
            _productsGroupButton.SetBounds(12, top, width, 28);
            top += 32;
        }

        _productsButton.Visible = _canOpenProducts && (_sidebarCollapsed || _productsExpanded);
        if (_productsButton.Visible)
        {
            _productsButton.Text = _sidebarCollapsed ? "Prod" : "Products";
            StyleSidebarItem(_productsButton);
            _productsButton.SetBounds(12, top, width, 40);
        }
    }

    private void ShowStatus(string message)
    {
        _statusLabel.Text = message;
        _statusLabel.Visible = true;
        _statusLabel.BringToFront();
    }

    private static Button CreateGroupButton(string text)
    {
        var button = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.White,
            ForeColor = Theme.TextMuted,
            Font = Theme.LabelFont,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand,
            Padding = new Padding(8, 0, 8, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static Button CreateItemButton(string text)
    {
        var button = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            Font = Theme.LabelFont,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand,
            Padding = new Padding(12, 0, 8, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        StyleItem(button, false);
        return button;
    }

    private void StyleSidebarItem(Button button)
    {
        button.TextAlign = _sidebarCollapsed ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
        button.Padding = _sidebarCollapsed ? new Padding(4, 0, 4, 0) : new Padding(12, 0, 8, 0);
    }

    private static void StyleItem(Button button, bool selected)
    {
        button.BackColor = selected ? Theme.GreenSoft : Theme.White;
        button.ForeColor = selected ? Theme.GreenDeep : Theme.TextPrimary;
    }

    private static void StyleGhostButton(Button button, string text)
    {
        button.Text = text;
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Theme.GreenSoft;
        button.ForeColor = Theme.GreenDeep;
        button.Font = Theme.LabelFont;
        button.Cursor = Cursors.Hand;
        button.FlatAppearance.BorderSize = 0;
    }

    private static void ConfigureLabel(Label label, string text, Font font, Color color)
    {
        label.Text = text;
        label.Font = font;
        label.ForeColor = color;
        label.AutoSize = false;
        label.AutoEllipsis = false;
        label.UseMnemonic = false;
    }
}
