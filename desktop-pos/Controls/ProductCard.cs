using desktop_pos.Helpers;
using desktop_pos.Models;

namespace desktop_pos.Controls;

public sealed class ProductCard : Panel
{
    private readonly PictureBox _imageBox;
    private readonly Panel _placeholder;
    private readonly Label _tagLabel;
    private readonly Label _nameLabel;
    private readonly Label _priceLabel;
    private readonly Label _stockLabel;
    private readonly Label _qtyBadge;
    private readonly PosProductDto _product;
    private readonly System.Windows.Forms.Timer _hoverTimer;
    private bool _hover;
    private bool _ready;
    private int _nameHeight;
    private float _lift;
    private float _liftTarget;

    public ProductCard(PosProductDto product, decimal displayPrice)
    {
        _product = product;
        Margin = new Padding(5);
        BackColor = Theme.Workspace;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        _hoverTimer = new System.Windows.Forms.Timer { Interval = 15 };
        _hoverTimer.Tick += (_, _) => StepLift();

        _imageBox = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Theme.EmeraldSoft,
            Visible = false
        };
        _imageBox.Resize += (_, _) => ApplyRoundedRegion(_imageBox, S(10));

        _placeholder = new Panel { BackColor = Theme.White };
        _placeholder.Paint += Placeholder_Paint;
        _placeholder.Resize += (_, _) => ApplyRoundedRegion(_placeholder, S(10));

        _tagLabel = new Label
        {
            Text = ShortTag(product),
            Font = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold),
            ForeColor = Theme.LoginEmerald800,
            BackColor = Theme.EmeraldSoft,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            UseMnemonic = false
        };

        _nameLabel = new Label
        {
            Text = product.Name ?? "Product",
            Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            ForeColor = Theme.LoginSlate900,
            AutoSize = false,
            AutoEllipsis = true,
            UseMnemonic = false,
            TextAlign = ContentAlignment.TopLeft,
            BackColor = Theme.White
        };

        _priceLabel = new Label
        {
            Text = displayPrice.ToString("0.00"),
            Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold),
            ForeColor = Theme.LoginEmerald700,
            AutoSize = false,
            UseMnemonic = false,
            BackColor = Theme.White
        };

        _stockLabel = new Label
        {
            Text = $"Stock {product.StockQuantity:0.##}",
            Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold),
            ForeColor = product.StockQuantity <= 0 ? Theme.RoseText : Theme.LoginSlate500,
            BackColor = product.StockQuantity <= 0 ? Theme.RoseSoft : Theme.LoginSlate100,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            UseMnemonic = false
        };

        _qtyBadge = new Label
        {
            Text = string.Empty,
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
            ForeColor = Theme.White,
            BackColor = Theme.LoginEmerald700,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            Visible = false,
            UseMnemonic = false
        };

        Controls.Add(_imageBox);
        Controls.Add(_placeholder);
        Controls.Add(_tagLabel);
        Controls.Add(_nameLabel);
        Controls.Add(_priceLabel);
        Controls.Add(_stockLabel);
        Controls.Add(_qtyBadge);

        Click += (_, _) => Selected?.Invoke(this, _product);
        foreach (Control child in Controls)
        {
            child.Click += (_, _) => Selected?.Invoke(this, _product);
            child.Cursor = Cursors.Hand;
        }

        MouseEnter += (_, _) => SetHover(true);
        MouseLeave += (_, _) => SetHover(false);
        foreach (Control child in Controls)
        {
            child.MouseEnter += (_, _) => SetHover(true);
            child.MouseLeave += (_, _) =>
            {
                if (!ClientRectangle.Contains(PointToClient(Cursor.Position)))
                {
                    SetHover(false);
                }
            };
        }

        _ready = true;
        _nameHeight = S(32);
        Width = S(168);
        Height = S(148);
        LayoutCard();
    }

    public event EventHandler<PosProductDto>? Selected;

    public PosProductDto Product => _product;

    public void SetImage(Image? image)
    {
        _imageBox.Image?.Dispose();
        _imageBox.Image = image;
        var hasImage = image != null;
        _imageBox.Visible = hasImage;
        _placeholder.Visible = !hasImage;
        _tagLabel.Visible = !hasImage;
    }

    public void SetPrice(decimal displayPrice)
    {
        _priceLabel.Text = displayPrice.ToString("0.00");
    }

    public void SetCartQuantity(decimal quantity)
    {
        var show = quantity > 0;
        _qtyBadge.Visible = show;
        _qtyBadge.Text = quantity.ToString("0.##");
        if (show)
        {
            _qtyBadge.BringToFront();
        }
    }

    public void SetCardWidth(int width)
    {
        SetCardSize(width, MeasureNameHeight(width));
    }

    public void SetCardSize(int width, int nameHeight)
    {
        Margin = new Padding(S(4));
        Width = Math.Max(S(110), width);
        _nameHeight = Math.Max(S(18), nameHeight);
        LayoutCard();
    }

    public int MeasureNameHeight(int width)
    {
        var pad = S(8);
        var inner = Math.Max(S(80), Math.Max(S(110), width) - (pad * 2));
        var oneLine = Math.Max(S(18), _nameLabel.Font.Height + S(2));
        var measured = TextRenderer.MeasureText(
            _nameLabel.Text,
            _nameLabel.Font,
            new Size(inner, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
        return Math.Min(oneLine * 2, Math.Max(oneLine, measured.Height));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Workspace);
        var bounds = CardBounds();
        var radius = S(16);
        if (_lift > 0.4f)
        {
            using var shadow = new SolidBrush(Color.FromArgb(28, Theme.LoginSlate700));
            var shadowBounds = new Rectangle(bounds.X, Math.Min(Height - bounds.Height, bounds.Y + S(3)), bounds.Width, bounds.Height);
            GraphicsHelper.FillRoundedRectangle(e.Graphics, shadow, shadowBounds, radius);
        }

        using var fill = new SolidBrush(Theme.White);
        using var pen = new Pen(_hover ? Theme.LoginEmerald600 : Theme.LoginSlate200, 1.2f);
        GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, radius);
        GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, radius);
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        LayoutCard();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hoverTimer.Stop();
            _hoverTimer.Dispose();
            _imageBox.Image?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void LayoutCard()
    {
        if (!_ready)
        {
            return;
        }

        var pad = S(8);
        var liftRoom = LiftRoom();
        var topShift = liftRoom - (int)Math.Round(_lift);
        var inner = Math.Max(S(80), Width - (pad * 2));
        var imageHeight = S(62);
        var nameHeight = Math.Max(S(18), _nameHeight);
        var priceHeight = S(22);
        var imageTop = pad + topShift;
        _imageBox.SetBounds(pad, imageTop, inner, imageHeight);
        _placeholder.SetBounds(pad, imageTop, inner, imageHeight);
        _tagLabel.SetBounds(pad, imageTop + imageHeight - S(18), inner, S(14));
        var nameTop = imageTop + imageHeight + S(6);
        _nameLabel.SetBounds(pad, nameTop, inner, nameHeight);
        var restNameTop = pad + liftRoom + imageHeight + S(6);
        Height = restNameTop + nameHeight + S(4) + priceHeight + pad;
        var priceTop = nameTop + nameHeight + S(4);
        _priceLabel.SetBounds(pad, priceTop, Math.Max(S(48), inner / 2), priceHeight);
        var stockWidth = Math.Min(S(68), Math.Max(S(54), inner / 2));
        _stockLabel.SetBounds(Width - pad - stockWidth, priceTop + S(1), stockWidth, S(18));
        ApplyStockRegion();
        _qtyBadge.SetBounds(Width - S(30), topShift + S(6), S(22), S(20));
        ApplyRoundedRegion(_placeholder, S(10));
        ApplyRoundedRegion(_imageBox, S(10));
        _placeholder.SendToBack();
        _imageBox.SendToBack();
        _tagLabel.BringToFront();
        if (_qtyBadge.Visible)
        {
            _qtyBadge.BringToFront();
        }
    }

    private void Placeholder_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.Clear(Theme.White);
        using var fill = new SolidBrush(Theme.EmeraldSoft);
        GraphicsHelper.FillRoundedRectangle(
            e.Graphics,
            fill,
            new Rectangle(0, 0, _placeholder.Width - 1, _placeholder.Height - 1),
            S(10));
        var iconSize = S(22);
        var iconTop = Math.Max(S(6), (_placeholder.Height - S(18) - iconSize) / 2);
        var icon = new Rectangle((_placeholder.Width - iconSize) / 2, iconTop, iconSize, iconSize);
        GraphicsHelper.DrawBookIcon(e.Graphics, icon, Color.FromArgb(180, Theme.LoginEmerald700));
    }

    private void ApplyStockRegion()
    {
        ApplyRoundedRegion(_stockLabel, Math.Max(1, _stockLabel.Height / 2));
    }

    private static void ApplyRoundedRegion(Control control, int radius)
    {
        ApplyRoundedRegion(control, new Rectangle(0, 0, control.Width, control.Height), radius);
    }

    private static void ApplyRoundedRegion(Control control, Rectangle bounds, int radius)
    {
        if (bounds.Width <= 1 || bounds.Height <= 1)
        {
            return;
        }

        using var path = GraphicsHelper.CreateRoundedRectangle(bounds, radius);
        control.Region?.Dispose();
        control.Region = new Region(path);
    }

    private Rectangle CardBounds()
    {
        var liftRoom = LiftRoom();
        var topShift = liftRoom - (int)Math.Round(_lift);
        return new Rectangle(0, topShift, Math.Max(1, Width - 1), Math.Max(1, Height - liftRoom - 1));
    }

    private int LiftRoom()
    {
        return S(5);
    }

    private void SetHover(bool hover)
    {
        _hover = hover;
        _liftTarget = hover ? LiftRoom() : 0;
        _hoverTimer.Start();
        Invalidate();
    }

    private void StepLift()
    {
        var next = _lift + ((_liftTarget - _lift) * 0.38f);
        if (Math.Abs(_liftTarget - next) < 0.35f)
        {
            _lift = _liftTarget;
            _hoverTimer.Stop();
        }
        else
        {
            _lift = next;
        }

        LayoutCard();
        Invalidate();
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
    }

    private static string ShortTag(PosProductDto product)
    {
        var name = product.Name ?? string.Empty;
        var category = product.CategoryName ?? string.Empty;
        if (ContainsWord(name, "pizza") || ContainsWord(category, "pizza"))
        {
            return "PIZZA";
        }

        if (ContainsWord(name, "wrap") || ContainsWord(category, "wrap"))
        {
            return "WRAP";
        }

        if (ContainsWord(name, "burg") || ContainsWord(category, "burg"))
        {
            return "BURGER";
        }

        if (ContainsWord(category, "platter"))
        {
            return "PLATTER";
        }

        if (ContainsWord(category, "handi"))
        {
            return "HANDI";
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            return "ITEM";
        }

        var firstWord = category.Trim().ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        return firstWord.Length <= 10 ? firstWord : firstWord[..10];
    }

    private static bool ContainsWord(string value, string word)
    {
        return value.Contains(word, StringComparison.OrdinalIgnoreCase);
    }
}
