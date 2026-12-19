using System.Drawing.Drawing2D;
using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class BrandPanel : Panel
{
    private readonly Label _markLabel;
    private readonly Label _brandLabel;
    private readonly Label _subtitleLabel;
    private readonly Label _copyLabel;
    private readonly Label _featureOneTitle;
    private readonly Label _featureOneDetail;
    private readonly Label _featureTwoTitle;
    private readonly Label _featureTwoDetail;
    private readonly Label _featureThreeTitle;
    private readonly Label _featureThreeDetail;
    private bool _layingOut;

    public BrandPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.None;
        BackColor = Theme.GreenDeep;
        Padding = new Padding(36, 40, 56, 28);
        MinimumSize = new Size(380, 0);

        _markLabel = CreateLabel("SP", new Font("Segoe UI Semibold", 18f, FontStyle.Bold), Color.White);
        _markLabel.TextAlign = ContentAlignment.MiddleCenter;
        _markLabel.BackColor = Color.FromArgb(46, 255, 255, 255);
        _markLabel.AutoSize = false;

        _brandLabel = CreateLabel("SmartPos", Theme.BrandFont, Color.White);
        _subtitleLabel = CreateLabel("Point of Sale Desktop", new Font("Segoe UI", 12f), Color.FromArgb(230, 255, 255, 255));
        _copyLabel = CreateLabel(
            "Manage sales, products, and store operations from one secure workspace.",
            new Font("Segoe UI", 10.5f),
            Color.FromArgb(235, 255, 255, 255));

        _featureOneTitle = CreateLabel("Fast checkout", new Font("Segoe UI Semibold", 11f, FontStyle.Bold), Color.White);
        _featureOneDetail = CreateLabel("Scan, add, and complete sales quickly.", new Font("Segoe UI", 9.5f), Color.FromArgb(225, 255, 255, 255));
        _featureTwoTitle = CreateLabel("Secure session", new Font("Segoe UI Semibold", 11f, FontStyle.Bold), Color.White);
        _featureTwoDetail = CreateLabel("Sign in with the same branch, admin, or host account.", new Font("Segoe UI", 9.5f), Color.FromArgb(225, 255, 255, 255));
        _featureThreeTitle = CreateLabel("Branch ready", new Font("Segoe UI Semibold", 11f, FontStyle.Bold), Color.White);
        _featureThreeDetail = CreateLabel("Works with your assigned store location.", new Font("Segoe UI", 9.5f), Color.FromArgb(225, 255, 255, 255));

        Controls.Add(_markLabel);
        Controls.Add(_brandLabel);
        Controls.Add(_subtitleLabel);
        Controls.Add(_copyLabel);
        Controls.Add(_featureOneTitle);
        Controls.Add(_featureOneDetail);
        Controls.Add(_featureTwoTitle);
        Controls.Add(_featureTwoDetail);
        Controls.Add(_featureThreeTitle);
        Controls.Add(_featureThreeDetail);

        LayoutContent();
    }

    public void RefreshLayout()
    {
        LayoutContent();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        LayoutContent();
    }


    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var brush = new LinearGradientBrush(ClientRectangle, Theme.GreenDeep, Theme.GreenBright, 135f))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        using var soft = new SolidBrush(Color.FromArgb(28, 255, 255, 255));
        using var softer = new SolidBrush(Color.FromArgb(18, 255, 255, 255));
        graphics.FillEllipse(soft, -80, -60, 240, 240);
        graphics.FillEllipse(softer, Width - 160, Height - 180, 260, 260);
        graphics.FillEllipse(soft, Width - 90, 80, 140, 140);

        using var ringPen = new Pen(Color.FromArgb(40, 255, 255, 255), 2f);
        graphics.DrawEllipse(ringPen, 48, Height - 210, 120, 120);

        base.OnPaint(e);
    }

    private void LayoutContent()
    {
        if (_layingOut || ClientSize.Width <= 0 || _markLabel == null || _featureThreeDetail == null)
        {
            return;
        }

        _layingOut = true;
        try
        {
            LayoutContentCore();
        }
        finally
        {
            _layingOut = false;
        }
    }

    private void LayoutContentCore()
    {
        var left = Padding.Left;
        var width = Math.Max(160, ClientSize.Width - Padding.Left - Padding.Right - 12);
        var top = Padding.Top;

        _markLabel.SetBounds(left, top, 64, 64);

        var y = top + 80;
        y = PlaceWrapped(_brandLabel, left, y, width, 6);
        y = PlaceWrapped(_subtitleLabel, left, y, width, 10);
        y = PlaceWrapped(_copyLabel, left, y, width, 22);
        y = PlaceFeature(_featureOneTitle, _featureOneDetail, left, y, width);
        y = PlaceFeature(_featureTwoTitle, _featureTwoDetail, left, y, width);
        PlaceFeature(_featureThreeTitle, _featureThreeDetail, left, y, width);
    }

    private static int PlaceFeature(Label title, Label detail, int left, int top, int width)
    {
        var next = PlaceWrapped(title, left, top, width, 2);
        return PlaceWrapped(detail, left, next, width, 14);
    }

    private static int PlaceWrapped(Label label, int left, int top, int width, int gapAfter)
    {
        var height = MeasureWrappedHeight(label, width);
        label.AutoSize = false;
        label.SetBounds(left, top, width, height);
        return top + height + gapAfter;
    }

    private static int MeasureWrappedHeight(Label label, int width)
    {
        var size = TextRenderer.MeasureText(
            $"{label.Text} ",
            label.Font,
            new Size(Math.Max(40, width - 4), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);

        return Math.Max(label.Font.Height + 6, size.Height + 8);
    }

    private static Label CreateLabel(string text, Font font, Color color)
    {
        return new Label
        {
            Text = text,
            Font = font,
            ForeColor = color,
            BackColor = Color.Transparent,
            AutoSize = false,
            AutoEllipsis = false,
            UseMnemonic = false
        };
    }
}
