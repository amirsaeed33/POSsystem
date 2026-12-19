using desktop_pos.Controls;
using desktop_pos.Helpers;
using desktop_pos.Services;

namespace desktop_pos.Forms;

public sealed class LoginForm : Form
{
    private readonly AbpApiClient _apiClient;
    private readonly AuthService _authService;
    private readonly BrandPanel _brandPanel;
    private readonly Panel _rightPanel;
    private readonly Panel _cardPanel;
    private readonly Label _titleLabel;
    private readonly Label _subtitleLabel;
    private readonly Label _userLabel;
    private readonly ModernTextField _userField;
    private readonly Label _userErrorLabel;
    private readonly Label _passwordLabel;
    private readonly ModernTextField _passwordField;
    private readonly Label _passwordErrorLabel;
    private readonly Label _statusLabel;
    private readonly ModernButton _loginButton;
    private readonly ProgressBar _progressBar;
    private bool _busy;
    private bool _layoutPosted;

    public LoginForm()
    {
        _apiClient = new AbpApiClient();
        _authService = new AuthService(_apiClient);

        _brandPanel = new BrandPanel();
        _rightPanel = new Panel();
        _cardPanel = new Panel();
        _titleLabel = new Label();
        _subtitleLabel = new Label();
        _userLabel = new Label();
        _userField = new ModernTextField();
        _userErrorLabel = new Label();
        _passwordLabel = new Label();
        _passwordField = new ModernTextField();
        _passwordErrorLabel = new Label();
        _statusLabel = new Label();
        _loginButton = new ModernButton();
        _progressBar = new ProgressBar();

        InitializeForm();
        BuildLayout();
        WireEvents();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _apiClient.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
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

    private void InitializeForm()
    {
        Text = "SmartPos Login";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        WindowState = FormWindowState.Normal;
        MinimumSize = new Size(1040, 700);
        ClientSize = new Size(1140, 740);
        BackColor = Theme.Surface;
        Font = Theme.BodyFont;
        DoubleBuffered = true;
        KeyPreview = true;
    }

    private void BuildLayout()
    {
        _rightPanel.Dock = DockStyle.None;
        _rightPanel.BackColor = Theme.Surface;
        _rightPanel.Padding = new Padding(24);
        _rightPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _brandPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;

        _cardPanel.BackColor = Theme.White;
        _cardPanel.Padding = new Padding(36, 32, 36, 28);
        _cardPanel.Paint += CardPanel_Paint;

        ConfigureWrappedLabel(_titleLabel, "Welcome back", Theme.HeadingFont, Theme.TextPrimary);
        ConfigureWrappedLabel(_subtitleLabel, "Sign in with your username or email.", Theme.BodyFont, Theme.TextMuted);

        ConfigureLabel(_userLabel, "Username or Email");
        ConfigureErrorLabel(_userErrorLabel);
        _userField.PlaceholderText = "Enter username or email";
        _userField.Height = 48;

        ConfigureLabel(_passwordLabel, "Password");
        ConfigureErrorLabel(_passwordErrorLabel);
        _passwordField.PlaceholderText = "Enter password";
        _passwordField.UsePasswordChar = true;
        _passwordField.Height = 48;

        _statusLabel.AutoSize = false;
        _statusLabel.AutoEllipsis = false;
        _statusLabel.UseMnemonic = false;
        _statusLabel.Font = Theme.BodyFont;
        _statusLabel.ForeColor = Theme.Danger;
        _statusLabel.Visible = false;

        _loginButton.Text = "Login";
        _loginButton.Height = 48;

        _progressBar.Style = ProgressBarStyle.Marquee;
        _progressBar.MarqueeAnimationSpeed = 30;
        _progressBar.Height = 6;
        _progressBar.Visible = false;

        _cardPanel.Controls.Add(_titleLabel);
        _cardPanel.Controls.Add(_subtitleLabel);
        _cardPanel.Controls.Add(_userLabel);
        _cardPanel.Controls.Add(_userField);
        _cardPanel.Controls.Add(_userErrorLabel);
        _cardPanel.Controls.Add(_passwordLabel);
        _cardPanel.Controls.Add(_passwordField);
        _cardPanel.Controls.Add(_passwordErrorLabel);
        _cardPanel.Controls.Add(_statusLabel);
        _cardPanel.Controls.Add(_progressBar);
        _cardPanel.Controls.Add(_loginButton);

        _rightPanel.Controls.Add(_cardPanel);
        Controls.Add(_rightPanel);
        Controls.Add(_brandPanel);

        LayoutPanels();
        LayoutCardContents();
    }

    private void WireEvents()
    {
        _loginButton.Click += async (_, _) => await LoginAsync();
        _userField.TextChanged += (_, _) => ClearFieldError(_userErrorLabel);
        _passwordField.TextChanged += (_, _) => ClearFieldError(_passwordErrorLabel);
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
            LayoutPanels();
            _userField.FocusInput();
        };
        SizeChanged += (_, _) => LayoutPanels();
        _cardPanel.Resize += (_, _) => LayoutCardContents();
        _rightPanel.Resize += (_, _) => LayoutPanels();
    }

    private void LayoutPanels()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        var brandWidth = Math.Max(420, (int)(ClientSize.Width * 0.38));
        brandWidth = Math.Min(brandWidth, Math.Max(420, ClientSize.Width - 520));
        _brandPanel.SetBounds(0, 0, brandWidth, ClientSize.Height);
        _rightPanel.SetBounds(brandWidth, 0, Math.Max(200, ClientSize.Width - brandWidth), ClientSize.Height);
        _brandPanel.RefreshLayout();
        CenterCard();
    }

    private void CenterCard()
    {
        var cardWidth = Math.Min(460, Math.Max(360, _rightPanel.ClientSize.Width - 80));
        _cardPanel.Width = cardWidth;
        LayoutCardContents();

        var cardHeight = Math.Max(540, MeasureCardHeight());
        _cardPanel.Height = cardHeight;
        _cardPanel.Left = Math.Max(16, (_rightPanel.ClientSize.Width - cardWidth) / 2);
        _cardPanel.Top = Math.Max(16, (_rightPanel.ClientSize.Height - cardHeight) / 2);
        LayoutCardContents();
    }

    private int MeasureCardHeight()
    {
        var contentWidth = Math.Max(200, _cardPanel.Width - _cardPanel.Padding.Horizontal);
        var height = _cardPanel.Padding.Vertical;
        height += MeasureLabel(_titleLabel, contentWidth) + 6;
        height += MeasureLabel(_subtitleLabel, contentWidth) + 18;
        height += MeasureLabel(_userLabel, contentWidth) + 6;
        height += 48 + 6;
        height += Math.Max(20, MeasureLabel(_userErrorLabel, contentWidth)) + 10;
        height += MeasureLabel(_passwordLabel, contentWidth) + 6;
        height += 48 + 6;
        height += Math.Max(20, MeasureLabel(_passwordErrorLabel, contentWidth)) + 10;
        height += Math.Max(52, MeasureLabel(_statusLabel, contentWidth)) + 12;
        height += 6 + 12;
        height += 48;
        return height;
    }

    private void LayoutCardContents()
    {
        var contentWidth = Math.Max(200, _cardPanel.ClientSize.Width - _cardPanel.Padding.Horizontal);
        var left = _cardPanel.Padding.Left;
        var top = _cardPanel.Padding.Top;

        var y = top;
        y = PlaceWrapped(_titleLabel, left, y, contentWidth, 6);
        y = PlaceWrapped(_subtitleLabel, left, y, contentWidth, 18);
        y = PlaceWrapped(_userLabel, left, y, contentWidth, 6);
        Place(_userField, left, y, contentWidth, 48);
        y += 54;
        y = PlaceWrapped(_userErrorLabel, left, y, contentWidth, 10, 20);
        y = PlaceWrapped(_passwordLabel, left, y, contentWidth, 6);
        Place(_passwordField, left, y, contentWidth, 48);
        y += 54;
        y = PlaceWrapped(_passwordErrorLabel, left, y, contentWidth, 10, 20);
        y = PlaceWrapped(_statusLabel, left, y, contentWidth, 12, 52);
        Place(_progressBar, left, y, contentWidth, 6);
        y += 18;
        Place(_loginButton, left, y, contentWidth, 48);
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
            RelayoutAfterMessage();
            return;
        }

        SetBusy(true);
        try
        {
            await _authService.LoginAsync(_userField.Text, _passwordField.Text);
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
        using var salesForm = new SalesForm();
        salesForm.ShowDialog();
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
        _loginButton.Enabled = !busy;
        _loginButton.Text = busy ? "Signing in..." : "Login";
        _progressBar.Visible = busy;
        UseWaitCursor = busy;
    }

    private void ShowStatus(string message, bool success)
    {
        _statusLabel.Text = message;
        _statusLabel.ForeColor = success ? Theme.GreenButton : Theme.Danger;
        _statusLabel.Visible = true;
        RelayoutAfterMessage();
    }

    private void HideStatus()
    {
        _statusLabel.Visible = false;
        _statusLabel.Text = string.Empty;
        RelayoutAfterMessage();
    }

    private void RelayoutAfterMessage()
    {
        CenterCard();
    }

    private void ClearFieldError(Label errorLabel)
    {
        errorLabel.Visible = false;
        errorLabel.Text = string.Empty;
        RelayoutAfterMessage();
    }

    private static void ConfigureLabel(Label label, string text)
    {
        ConfigureWrappedLabel(label, text, Theme.LabelFont, Theme.TextPrimary);
    }

    private static void ConfigureErrorLabel(Label label)
    {
        ConfigureWrappedLabel(label, string.Empty, new Font("Segoe UI", 8.5f, FontStyle.Regular), Theme.Danger);
        label.Visible = false;
    }

    private static void ConfigureWrappedLabel(Label label, string text, Font font, Color color)
    {
        label.Text = text;
        label.Font = font;
        label.ForeColor = color;
        label.AutoSize = false;
        label.AutoEllipsis = false;
        label.UseMnemonic = false;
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

    private void CardPanel_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var bounds = new Rectangle(0, 0, _cardPanel.Width - 1, _cardPanel.Height - 1);
        using var fill = new SolidBrush(Theme.White);
        using var pen = new Pen(Theme.CardBorder, 1f);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, 18);
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, 18);
    }
}
