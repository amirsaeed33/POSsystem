using System.Drawing.Drawing2D;
using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class BrandPanel : Panel
{
    public BrandPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.None;
        BackColor = Theme.LoginEmerald900;
        MinimumSize = new Size(380, 0);
    }

    public void RefreshLayout()
    {
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using (var brush = new LinearGradientBrush(
            ClientRectangle,
            Theme.LoginEmerald900,
            Theme.LoginEmerald600,
            145f))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        DrawDotGrid(graphics);
        DrawAccents(graphics);

        var left = S(36);
        var right = Math.Max(left + S(220), ClientSize.Width - S(36));
        var width = right - left;
        var footerTop = Math.Max(S(520), Height - S(64));
        var cardsTop = Math.Min(Math.Max(S(248), S(118) + S(120)), footerTop - S(278));

        DrawBrandHeader(graphics, left, S(32));
        DrawHeadline(graphics, left, width, cardsTop);
        DrawFeatureCards(graphics, left, width, cardsTop);
        DrawFooter(graphics, left, width, footerTop);

        base.OnPaint(e);
    }

    private void DrawDotGrid(Graphics graphics)
    {
        using var dot = new SolidBrush(Color.FromArgb(23, 255, 255, 255));
        var step = Math.Max(16, S(22));
        var dotSize = Math.Max(2, S(2));
        for (var y = S(8); y < Height; y += step)
        {
            for (var x = S(8); x < Width; x += step)
            {
                graphics.FillEllipse(dot, x, y, dotSize, dotSize);
            }
        }
    }

    private void DrawAccents(Graphics graphics)
    {
        using var glow = new SolidBrush(Color.FromArgb(18, 255, 255, 255));
        using var mint = new SolidBrush(Color.FromArgb(26, 110, 231, 183));
        graphics.FillEllipse(glow, Width - S(150), -S(70), S(230), S(230));
        graphics.FillEllipse(mint, -S(80), Height - S(170), S(240), S(240));

        DrawRotatedGlass(graphics, Width - S(78), S(150), S(110), 12f);
        DrawRotatedGlass(graphics, -S(18), Height - S(150), S(78), 12f);
    }

    private void DrawRotatedGlass(Graphics graphics, int x, int y, int size, float angle)
    {
        var state = graphics.Save();
        graphics.TranslateTransform(x + size / 2f, y + size / 2f);
        graphics.RotateTransform(angle);
        var bounds = new Rectangle(-size / 2, -size / 2, size, size);
        using var fill = new SolidBrush(Color.FromArgb(8, 255, 255, 255));
        using var pen = new Pen(Color.FromArgb(22, 255, 255, 255), 1f);
        GraphicsHelper.FillRoundedRectangle(graphics, fill, bounds, S(18));
        GraphicsHelper.DrawRoundedRectangle(graphics, pen, bounds, S(18));
        graphics.Restore(state);
    }

    private void DrawBrandHeader(Graphics graphics, int left, int top)
    {
        var badge = new Rectangle(left, top, S(44), S(44));
        using var badgeFill = new SolidBrush(Color.FromArgb(38, 255, 255, 255));
        using var badgePen = new Pen(Color.FromArgb(50, 255, 255, 255), 1f);
        GraphicsHelper.FillRoundedRectangle(graphics, badgeFill, badge, S(12));
        GraphicsHelper.DrawRoundedRectangle(graphics, badgePen, badge, S(12));

        using var markFont = new Font("Segoe UI Semibold", 12f, FontStyle.Bold);
        TextRenderer.DrawText(
            graphics,
            "SP",
            markFont,
            badge,
            Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using var brandFont = new Font("Segoe UI Semibold", 16f, FontStyle.Bold);
        using var subtitleFont = new Font("Segoe UI", 9f, FontStyle.Regular);
        TextRenderer.DrawText(
            graphics,
            "SmartPos",
            brandFont,
            new Rectangle(left + S(56), top, S(240), S(28)),
            Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(
            graphics,
            "Point of Sale Desktop",
            subtitleFont,
            new Rectangle(left + S(56), top + S(26), S(240), S(22)),
            Color.FromArgb(220, 209, 250, 229),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private void DrawHeadline(Graphics graphics, int left, int width, int cardsTop)
    {
        using var font = new Font("Segoe UI Semibold", 16.5f, FontStyle.Bold);
        var text = "Manage sales, products, and store operations from one secure workspace.";
        var bounds = new Rectangle(left, S(118), Math.Min(width, S(360)), Math.Max(S(96), cardsTop - S(130)));
        TextRenderer.DrawText(
            graphics,
            text,
            font,
            bounds,
            Color.FromArgb(242, 255, 255, 255),
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
    }

    private void DrawFeatureCards(Graphics graphics, int left, int width, int top)
    {
        DrawFeatureCard(graphics, left, top, width, FeatureIcon.Bolt, "Fast checkout", "Scan, add, and complete sales quickly.");
        DrawFeatureCard(graphics, left, top + S(90), width, FeatureIcon.Shield, "Secure session", "Sign in with the same branch, admin, or host account.");
        DrawFeatureCard(graphics, left, top + S(180), width, FeatureIcon.Store, "Branch ready", "Works with your assigned store location.");
    }

    private void DrawFeatureCard(
        Graphics graphics,
        int left,
        int top,
        int width,
        FeatureIcon icon,
        string title,
        string detail)
    {
        var card = new Rectangle(left, top, width, S(82));
        using var fill = new SolidBrush(Color.FromArgb(16, 255, 255, 255));
        using var pen = new Pen(Color.FromArgb(28, 255, 255, 255), 1f);
        GraphicsHelper.FillRoundedRectangle(graphics, fill, card, S(12));
        GraphicsHelper.DrawRoundedRectangle(graphics, pen, card, S(12));

        var iconBox = new Rectangle(left + S(14), top + S(23), S(36), S(36));
        using var iconFill = new SolidBrush(Color.FromArgb(30, 255, 255, 255));
        using var iconPen = new Pen(Color.FromArgb(40, 255, 255, 255), 1f);
        GraphicsHelper.FillRoundedRectangle(graphics, iconFill, iconBox, S(8));
        GraphicsHelper.DrawRoundedRectangle(graphics, iconPen, iconBox, S(8));

        var iconBounds = new Rectangle(iconBox.X + S(9), iconBox.Y + S(9), S(18), S(18));
        var iconColor = Color.FromArgb(230, 209, 250, 229);
        switch (icon)
        {
            case FeatureIcon.Bolt:
                GraphicsHelper.DrawBoltIcon(graphics, iconBounds, iconColor);
                break;
            case FeatureIcon.Shield:
                GraphicsHelper.DrawShieldIcon(graphics, iconBounds, iconColor);
                break;
            default:
                GraphicsHelper.DrawStoreIcon(graphics, iconBounds, iconColor);
                break;
        }

        using var titleFont = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
        using var detailFont = new Font("Segoe UI", 9f, FontStyle.Regular);
        var textLeft = iconBox.Right + S(12);
        var textWidth = Math.Max(S(80), card.Right - textLeft - S(12));
        TextRenderer.DrawText(
            graphics,
            title,
            titleFont,
            new Rectangle(textLeft, top + S(12), textWidth, S(24)),
            Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(
            graphics,
            detail,
            detailFont,
            new Rectangle(textLeft, top + S(36), textWidth, S(40)),
            Color.FromArgb(200, 209, 250, 229),
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
    }

    private void DrawFooter(Graphics graphics, int left, int width, int top)
    {
        using var line = new Pen(Color.FromArgb(28, 255, 255, 255), 1f);
        graphics.DrawLine(line, left, top, left + width, top);

        var pill = new Rectangle(left, top + S(16), S(156), S(28));
        using var pillFill = new SolidBrush(Color.FromArgb(26, 255, 255, 255));
        using var pillPen = new Pen(Color.FromArgb(40, 255, 255, 255), 1f);
        GraphicsHelper.FillRoundedRectangle(graphics, pillFill, pill, S(14));
        GraphicsHelper.DrawRoundedRectangle(graphics, pillPen, pill, S(14));

        using var online = new SolidBrush(Color.FromArgb(110, 231, 183));
        graphics.FillEllipse(online, pill.X + S(10), pill.Y + S(10), S(8), S(8));

        using var footerFont = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        TextRenderer.DrawText(
            graphics,
            "System Online",
            footerFont,
            new Rectangle(pill.X + S(24), pill.Y, S(124), pill.Height),
            Color.FromArgb(236, 236, 253, 245),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(
            graphics,
            "v2.4 Desktop",
            footerFont,
            new Rectangle(left, top + S(16), width, S(28)),
            Color.FromArgb(180, 209, 250, 229),
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private int S(int value)
    {
        return DpiScale.Px(this, value);
    }

    private enum FeatureIcon
    {
        Bolt,
        Shield,
        Store
    }
}
