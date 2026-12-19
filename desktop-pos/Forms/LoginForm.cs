using System.Runtime.InteropServices;
using desktop_pos.Controls;
using desktop_pos.Helpers;
using desktop_pos.Services;

namespace desktop_pos.Forms;

public sealed class LoginForm : Form
{
    private const int WmNcHitTest = 0x84;
    private const int HtClient = 1;
    private const int HtLeft = 10;
    private const int HtRight = 11;
    private const int HtTop = 12;
    private const int HtTopLeft = 13;
    private const int HtTopRight = 14;
    private const int HtBottom = 15;
    private const int HtBottomLeft = 16;
    private const int HtBottomRight = 17;
    private const int ResizeGrip = 6;

    private readonly AbpApiClient _apiClient;
    private readonly AuthService _authService;
    private readonly BrandPanel _brandPanel;
    private readonly Panel _rightPanel;
    private readonly Panel _chromePanel;
    private readonly WindowCaptionButton _minimizeButton;
    private readonly WindowCaptionButton _maximizeButton;
    private readonly WindowCaptionButton _closeButton;
    private readonly Label _titleLabel;
    private readonly Label _subtitleLabel;
    private readonly Label _userLabel;
    private readonly ModernTextField _userField;
    private readonly Label _userErrorLabel;
    private readonly Label _passwordLabel;
    private readonly ModernTextField _passwordField;
    private readonly Label _passwordErrorLabel;
    private readonly CheckBox _rememberCheck;
    private readonly LinkLabel _forgotLink;
    private readonly Label _statusLabel;
    private readonly ModernButton _loginButton;
    private readonly Panel _footerLine;
    private readonly Label _helpLabel;
    private readonly LinkLabel _contactLink;
    private readonly Label _copyrightLabel;
    private bool _busy;
    private bool _layoutPosted;

    public LoginForm()
    {
        _apiClient = new AbpApiClient();
        _authService = new AuthService(_apiClient);

        _brandPanel = new BrandPanel();
        _rightPanel = new Panel();
        _chromePanel = new Panel();
        _minimizeButton = new WindowCaptionButton(WindowCaptionButton.CaptionKind.Minimize);
        _maximizeButton = new WindowCaptionButton(WindowCaptionButton.CaptionKind.Maximize);
        _closeButton = new WindowCaptionButton(WindowCaptionButton.CaptionKind.Close);
        _titleLabel = new Label();
        _subtitleLabel = new Label();
        _userLabel = new Label();
        _userField = new ModernTextField();
        _userErrorLabel = new Label();
        _passwordLabel = new Label();
        _passwordField = new ModernTextField();
        _passwordErrorLabel = new Label();
        _rememberCheck = new CheckBox();
        _forgotLink = new LinkLabel();
        _statusLabel = new Label();
        _loginButton = new ModernButton();
        _footerLine = new Panel();
        _helpLabel = new Label();
        _contactLink = new LinkLabel();
        _copyrightLabel = new Label();

        InitializeForm();
        BuildLayout();
        WireEvents();
        ApplyRememberedUserName();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var createParams = base.CreateParams;
            createParams.ClassStyle |= 0x00020000;
            return createParams;
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _apiClient.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ApplyWindowRegion();
        LayoutPanels();
        if (IsHandleCreated && !_layoutPosted)
        {
            _layoutPosted = true;
            BeginInvoke(() =>
            {
                _layoutPosted = false;
                LayoutPanels();
            });
        }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != WmNcHitTest || WindowState != FormWindowState.Normal || (int)m.Result != HtClient)
        {
            return;
        }

        var screenPoint = new Point(SignedLoWord(m.LParam), SignedHiWord(m.LParam));
        var clientPoint = PointToClient(screenPoint);
        m.Result = (IntPtr)HitTestResize(clientPoint);
    }

    private void InitializeForm()
    {
        Text = "SmartPos Login";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Normal;
        MinimumSize = new Size(1040, 680);
        ClientSize = new Size(1120, 720);
        ApplyDpiWindowSize();
        BackColor = Theme.White;
        Font = Theme.BodyFont;
        DoubleBuffered = true;
        KeyPreview = true;
        MaximizeBox = true;
        MinimizeBox = true;
    }

    private void BuildLayout()
    {
        _rightPanel.BackColor = Theme.White;
        _brandPanel.Cursor = Cursors.SizeAll;
        _chromePanel.BackColor = Theme.White;
        _chromePanel.Cursor = Cursors.SizeAll;

        ConfigureWrappedLabel(_titleLabel, "Welcome back", new Font("Segoe UI Semibold", 26f, FontStyle.Bold), Theme.LoginSlate900);
        ConfigureWrappedLabel(_subtitleLabel, "Sign in with your username or email to continue.", Theme.BodyFont, Theme.LoginSlate500);

        ConfigureLabel(_userLabel, "Username or Email");
        ConfigureErrorLabel(_userErrorLabel);
        _userField.PlaceholderText = "Enter username or email";
        _userField.LeadingIcon = ModernTextField.FieldIcon.User;
        _userField.Height = 46;

        ConfigureLabel(_passwordLabel, "Password");
        ConfigureErrorLabel(_passwordErrorLabel);
        _passwordField.PlaceholderText = "Enter your password";
        _passwordField.LeadingIcon = ModernTextField.FieldIcon.Lock;
        _passwordField.UsePasswordChar = true;
        _passwordField.Height = 46;

        _rememberCheck.Text = "Remember me";
        _rememberCheck.AutoSize = true;
        _rememberCheck.Font = Theme.BodyFont;
        _rememberCheck.ForeColor = Theme.LoginSlate600;
        _rememberCheck.BackColor = Theme.White;
        _rememberCheck.Cursor = Cursors.Hand;

        ConfigureLink(_forgotLink, "Forgot password?");
        ConfigureLink(_contactLink, "Contact administrator");

        _statusLabel.AutoSize = false;
        _statusLabel.AutoEllipsis = false;
        _statusLabel.UseMnemonic = false;
        _statusLabel.Font = Theme.BodyFont;
        _statusLabel.ForeColor = Theme.Danger;
        _statusLabel.Visible = false;

        _loginButton.Text = "Sign In";
        _loginButton.Height = 48;
        _loginButton.ShowTrailingArrow = true;
        _loginButton.FillColor = Theme.LoginEmerald700;
        _loginButton.HoverColor = Theme.LoginEmerald800;
        _loginButton.PressedColor = Theme.LoginEmerald900;
        _loginButton.CornerRadius = 10;

        _footerLine.BackColor = Theme.LoginSlate100;
        ConfigureWrappedLabel(_helpLabel, "Need help accessing your branch?", new Font("Segoe UI", 9f), Theme.LoginSlate500);
        ConfigureWrappedLabel(_copyrightLabel, "© 2026 SmartPos", new Font("Segoe UI", 9f), Theme.LoginSlate400);
        _copyrightLabel.TextAlign = ContentAlignment.MiddleRight;

        _chromePanel.Controls.Add(_minimizeButton);
        _chromePanel.Controls.Add(_maximizeButton);
        _chromePanel.Controls.Add(_closeButton);

        _rightPanel.Controls.Add(_chromePanel);
        _rightPanel.Controls.Add(_titleLabel);
        _rightPanel.Controls.Add(_subtitleLabel);
        _rightPanel.Controls.Add(_userLabel);
        _rightPanel.Controls.Add(_userField);
        _rightPanel.Controls.Add(_userErrorLabel);
        _rightPanel.Controls.Add(_passwordLabel);
        _rightPanel.Controls.Add(_passwordField);
        _rightPanel.Controls.Add(_passwordErrorLabel);
        _rightPanel.Controls.Add(_rememberCheck);
        _rightPanel.Controls.Add(_forgotLink);
        _rightPanel.Controls.Add(_statusLabel);
        _rightPanel.Controls.Add(_loginButton);
        _rightPanel.Controls.Add(_footerLine);
        _rightPanel.Controls.Add(_helpLabel);
        _rightPanel.Controls.Add(_contactLink);
        _rightPanel.Controls.Add(_copyrightLabel);

        Controls.Add(_rightPanel);
        Controls.Add(_brandPanel);
        LayoutPanels();
    }

    private void WireEvents()
    {
        _loginButton.Click += async (_, _) => await LoginAsync();
        _userField.TextChanged += (_, _) => ClearFieldError(_userErrorLabel);
        _passwordField.TextChanged += (_, _) => ClearFieldError(_passwordErrorLabel);
        _forgotLink.LinkClicked += (_, _) => ShowAdministratorHelp("Contact your administrator to reset your password.");
        _contactLink.LinkClicked += (_, _) => ShowAdministratorHelp("Contact your branch administrator for sign-in help.");
        _minimizeButton.Click += (_, _) => WindowState = FormWindowState.Minimized;
        _maximizeButton.Click += (_, _) => ToggleMaximize();
        _closeButton.Click += (_, _) => Close();
        _chromePanel.MouseDown += DragWindow;
        _brandPanel.MouseDown += DragWindow;
        _chromePanel.DoubleClick += (_, _) => ToggleMaximize();
        AcceptButton = null;
        KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                await LoginAsync();
            }
        };
        Shown += (_, _) =>
        {
            WindowState = FormWindowState.Normal;
            ApplyDpiWindowSize();
            ApplyWindowRegion();
            LayoutPanels();
            _userField.FocusInput();
        };
        SizeChanged += (_, _) =>
        {
            _maximizeButton.RestoreMode = WindowState == FormWindowState.Maximized;
            _maximizeButton.Invalidate();
            LayoutPanels();
        };
        _rightPanel.Resize += (_, _) => LayoutPanels();
    }

    private void ApplyRememberedUserName()
    {
        var remembered = LoginPreferences.LoadRememberedUserName();
        if (string.IsNullOrWhiteSpace(remembered))
        {
            return;
        }

        _userField.Text = remembered;
        _rememberCheck.Checked = true;
    }

    private void LayoutPanels()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        var brandWidth = Math.Max(S(420), (int)(ClientSize.Width * 0.42));
        brandWidth = Math.Min(brandWidth, Math.Max(S(420), ClientSize.Width - S(560)));
        _brandPanel.SetBounds(0, 0, brandWidth, ClientSize.Height);
        _rightPanel.SetBounds(brandWidth, 0, Math.Max(200, ClientSize.Width - brandWidth), ClientSize.Height);
        _brandPanel.RefreshLayout();
        LayoutRightPanel();
    }

    private void LayoutRightPanel()
    {
        var panelWidth = _rightPanel.ClientSize.Width;
        var panelHeight = _rightPanel.ClientSize.Height;
        _chromePanel.SetBounds(0, 0, panelWidth, S(44));
        _closeButton.SetBounds(panelWidth - S(48), S(8), S(36), S(28));
        _maximizeButton.SetBounds(_closeButton.Left - S(40), S(8), S(36), S(28));
        _minimizeButton.SetBounds(_maximizeButton.Left - S(40), S(8), S(36), S(28));

        var formWidth = Math.Min(S(460), Math.Max(S(320), panelWidth - S(88)));
        var left = Math.Max(S(28), (panelWidth - formWidth) / 2);
        var footerWidth = Math.Max(formWidth, panelWidth - S(72));
        var footerLeft = Math.Max(S(28), (panelWidth - footerWidth) / 2);
        var footerTop = panelHeight - S(72);
        _footerLine.SetBounds(footerLeft, footerTop, footerWidth, 1);
        LayoutHelpFooter(footerLeft, footerWidth, footerTop);

        var contentHeight = MeasureFormHeight(formWidth);
        var availableTop = S(56);
        var availableBottom = footerTop - S(16);
        var top = availableTop + Math.Max(0, (availableBottom - availableTop - contentHeight) / 2);
        LayoutFormContents(left, top, formWidth);
    }

    private void LayoutHelpFooter(int left, int formWidth, int footerTop)
    {
        var helpWidth = TextRenderer.MeasureText(_helpLabel.Text + " ", _helpLabel.Font).Width;
        var contactWidth = TextRenderer.MeasureText(_contactLink.Text + " ", _contactLink.Font).Width + 6;
        var copyrightWidth = TextRenderer.MeasureText(_copyrightLabel.Text + " ", _copyrightLabel.Font).Width + 4;
        _contactLink.AutoSize = false;
        _copyrightLabel.TextAlign = ContentAlignment.MiddleRight;

        if (helpWidth + contactWidth + copyrightWidth + S(24) <= formWidth)
        {
            _helpLabel.SetBounds(left, footerTop + S(16), helpWidth, S(22));
            _contactLink.SetBounds(left + helpWidth, footerTop + S(16), contactWidth, S(22));
            _copyrightLabel.SetBounds(left + formWidth - copyrightWidth, footerTop + S(16), copyrightWidth, S(22));
            return;
        }

        _helpLabel.SetBounds(left, footerTop + S(10), formWidth, S(20));
        _contactLink.SetBounds(left, footerTop + S(30), Math.Max(contactWidth, S(160)), S(20));
        _copyrightLabel.TextAlign = ContentAlignment.MiddleLeft;
        _copyrightLabel.SetBounds(left, footerTop + S(50), formWidth, S(18));
    }

    private int MeasureFormHeight(int width)
    {
        var height = 0;
        height += MeasureLabel(_titleLabel, width) + 6;
        height += MeasureLabel(_subtitleLabel, width) + 28;
        height += MeasureLabel(_userLabel, width) + 6;
        height += S(46) + 4;
        height += Math.Max(S(18), MeasureLabel(_userErrorLabel, width)) + 12;
        height += MeasureLabel(_passwordLabel, width) + 6;
        height += S(46) + 4;
        height += Math.Max(S(18), MeasureLabel(_passwordErrorLabel, width)) + 12;
        height += S(28);
        height += Math.Max(S(22), MeasureLabel(_statusLabel, width)) + 12;
        height += S(48);
        return height;
    }

    private void LayoutFormContents(int left, int top, int width)
    {
        var y = top;
        y = PlaceWrapped(_titleLabel, left, y, width, 6);
        y = PlaceWrapped(_subtitleLabel, left, y, width, 28);
        y = PlaceWrapped(_userLabel, left, y, width, 6);
        Place(_userField, left, y, width, S(46));
        y += S(50);
        y = PlaceWrapped(_userErrorLabel, left, y, width, 12, S(18));
        y = PlaceWrapped(_passwordLabel, left, y, width, 6);
        Place(_passwordField, left, y, width, S(46));
        y += S(50);
        y = PlaceWrapped(_passwordErrorLabel, left, y, width, 12, S(18));

        _rememberCheck.Location = new Point(left, y + 2);
        _forgotLink.AutoSize = true;
        _forgotLink.Location = new Point(left + width - _forgotLink.PreferredWidth, y + 2);
        y += S(28);
        y = PlaceWrapped(_statusLabel, left, y, width, 12, S(22));
        Place(_loginButton, left, y, width, S(48));
    }

    private async Task LoginAsync()
    {
        if (_busy)
        {
            return;
        }

        HideStatus();
        if (!ValidateInputs())
        {
            LayoutPanels();
            return;
        }

        SetBusy(true);
        try
        {
            await _authService.LoginAsync(_userField.Text, _passwordField.Text, _rememberCheck.Checked);
            LoginPreferences.SaveRememberedUserName(_userField.Text, _rememberCheck.Checked);
            ShowStatus("Login successful. Opening sales...", success: true);
            await OpenSalesAsync();
        }
        catch (ApiException ex)
        {
            ShowStatus(ex.Message, success: false);
        }
        catch (Exception)
        {
            ShowStatus("An unexpected error occurred while signing in.", success: false);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task OpenSalesAsync()
    {
        var bootstrap = new SessionBootstrapService(_apiClient);
        await bootstrap.LoadAsync();

        if (!SessionContext.BranchId.HasValue)
        {
            var branches = await bootstrap.GetBranchesAsync();
            if (branches.Count == 0)
            {
                throw new ApiException("No branch is available for this account.");
            }

            using var picker = new BranchPickerForm(branches);
            if (picker.ShowDialog(this) != DialogResult.OK || picker.SelectedBranch == null)
            {
                SessionContext.Clear();
                throw new ApiException("Select a branch to open Sales.");
            }

            bootstrap.ApplyBranch(picker.SelectedBranch);
        }
        else
        {
            await bootstrap.ApplyAssignedBranchAsync();
        }

        Hide();
        using var mainForm = new MainForm();
        mainForm.ShowDialog();
        Close();
    }

    private bool ValidateInputs()
    {
        var valid = true;
        if (string.IsNullOrWhiteSpace(_userField.Text))
        {
            _userErrorLabel.Text = "Username or email is required.";
            _userErrorLabel.Visible = true;
            valid = false;
        }

        if (string.IsNullOrWhiteSpace(_passwordField.Text))
        {
            _passwordErrorLabel.Text = "Password is required.";
            _passwordErrorLabel.Visible = true;
            valid = false;
        }

        if (!valid)
        {
            if (string.IsNullOrWhiteSpace(_userField.Text))
            {
                _userField.FocusInput();
            }
            else
            {
                _passwordField.FocusInput();
            }
        }

        return valid;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _userField.Enabled = !busy;
        _passwordField.Enabled = !busy;
        _rememberCheck.Enabled = !busy;
        _forgotLink.Enabled = !busy;
        _loginButton.Enabled = !busy;
        _loginButton.Text = busy ? "Signing in..." : "Sign In";
        _loginButton.ShowTrailingArrow = !busy;
        UseWaitCursor = busy;
    }

    private void ShowStatus(string message, bool success)
    {
        _statusLabel.Text = message;
        _statusLabel.ForeColor = success ? Theme.LoginEmerald700 : Theme.Danger;
        _statusLabel.Visible = true;
        LayoutPanels();
    }

    private void HideStatus()
    {
        _statusLabel.Visible = false;
        _statusLabel.Text = string.Empty;
        LayoutPanels();
    }

    private void ClearFieldError(Label errorLabel)
    {
        errorLabel.Visible = false;
        errorLabel.Text = string.Empty;
        LayoutPanels();
    }

    private void ShowAdministratorHelp(string message)
    {
        MessageBox.Show(this, message, "SmartPos", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == FormWindowState.Maximized
            ? FormWindowState.Normal
            : FormWindowState.Maximized;
    }

    private void DragWindow(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        ReleaseCapture();
        SendMessage(Handle, 0xA1, 0x2, 0);
    }

    private void ApplyDpiWindowSize()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        var work = Screen.FromControl(this).WorkingArea;
        var width = Math.Min(S(1120), work.Width - S(32));
        var height = Math.Min(S(740), work.Height - S(32));
        MinimumSize = new Size(Math.Min(S(980), work.Width - S(16)), Math.Min(S(640), work.Height - S(16)));
        if (WindowState == FormWindowState.Normal)
        {
            Size = new Size(Math.Min(width, work.Width - S(16)), Math.Min(height, work.Height - S(16)));
            Location = new Point(
                work.Left + Math.Max(0, (work.Width - Width) / 2),
                work.Top + Math.Max(0, (work.Height - Height) / 2));
        }
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
    }

    private void ApplyWindowRegion()
    {
        Region?.Dispose();
        if (WindowState == FormWindowState.Maximized || ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            Region = null;
            return;
        }

        using var path = GraphicsHelper.CreateRoundedRectangle(new Rectangle(0, 0, Width, Height), 16);
        Region = new Region(path);
    }

    private int HitTestResize(Point clientPoint)
    {
        var left = clientPoint.X <= ResizeGrip;
        var right = clientPoint.X >= ClientSize.Width - ResizeGrip;
        var top = clientPoint.Y <= ResizeGrip;
        var bottom = clientPoint.Y >= ClientSize.Height - ResizeGrip;

        if (top && left)
        {
            return HtTopLeft;
        }

        if (top && right)
        {
            return HtTopRight;
        }

        if (bottom && left)
        {
            return HtBottomLeft;
        }

        if (bottom && right)
        {
            return HtBottomRight;
        }

        if (left)
        {
            return HtLeft;
        }

        if (right)
        {
            return HtRight;
        }

        if (top)
        {
            return HtTop;
        }

        if (bottom)
        {
            return HtBottom;
        }

        return HtClient;
    }

    private static void ConfigureLabel(Label label, string text)
    {
        ConfigureWrappedLabel(label, text, Theme.LabelFont, Theme.LoginSlate700);
    }

    private static void ConfigureErrorLabel(Label label)
    {
        ConfigureWrappedLabel(label, string.Empty, new Font("Segoe UI", 8.5f, FontStyle.Regular), Theme.Danger);
        label.Visible = false;
    }

    private static void ConfigureLink(LinkLabel link, string text)
    {
        link.Text = text;
        link.AutoSize = true;
        link.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        link.LinkColor = Theme.LoginEmerald700;
        link.ActiveLinkColor = Theme.LoginEmerald800;
        link.VisitedLinkColor = Theme.LoginEmerald700;
        link.LinkBehavior = LinkBehavior.HoverUnderline;
        link.BackColor = Theme.White;
        link.Cursor = Cursors.Hand;
    }

    private static void ConfigureWrappedLabel(Label label, string text, Font font, Color color)
    {
        label.Text = text;
        label.Font = font;
        label.ForeColor = color;
        label.AutoSize = false;
        label.AutoEllipsis = false;
        label.UseMnemonic = false;
        label.BackColor = Theme.White;
    }

    private static int PlaceWrapped(Label label, int left, int top, int width, int gapAfter, int minHeight = 0)
    {
        var height = Math.Max(minHeight, MeasureLabel(label, width));
        label.AutoSize = false;
        label.SetBounds(left, top, width, height);
        return top + height + gapAfter;
    }

    private static int MeasureLabel(Label label, int width)
    {
        if (string.IsNullOrWhiteSpace(label.Text))
        {
            return Math.Max(label.Font.Height + 2, 18);
        }

        var size = TextRenderer.MeasureText(
            label.Text,
            label.Font,
            new Size(width, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);

        return Math.Max(label.Font.Height + 4, size.Height + 6);
    }

    private static void Place(Control control, int left, int top, int width, int height)
    {
        control.SetBounds(left, top, width, height);
    }

    private static int SignedLoWord(IntPtr value)
    {
        return (short)(value.ToInt64() & 0xFFFF);
    }

    private static int SignedHiWord(IntPtr value)
    {
        return (short)((value.ToInt64() >> 16) & 0xFFFF);
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
}
