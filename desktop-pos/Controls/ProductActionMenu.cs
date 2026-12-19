using System.Drawing.Drawing2D;
using desktop_pos.Helpers;

namespace desktop_pos.Controls;

public sealed class ProductActionMenu : ContextMenuStrip
{
    private readonly Image _editIcon;
    private readonly Image _deleteIcon;

    public ProductActionMenu()
    {
        _editIcon = CreateMenuIcon(GraphicsHelper.DrawPencilIcon, Theme.LoginEmerald700);
        _deleteIcon = CreateMenuIcon(GraphicsHelper.DrawTrashIcon, Theme.RoseText);
        Renderer = new ActionMenuRenderer();
        ShowImageMargin = true;
        ShowCheckMargin = false;
        DropShadowEnabled = true;
        AutoSize = true;
        MinimumSize = new Size(168, 0);
        BackColor = Theme.White;
        ForeColor = Theme.LoginSlate900;
        Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
        Padding = new Padding(8, 8, 8, 8);
        ImageScalingSize = new Size(16, 16);
    }

    public ToolStripMenuItem AddEditItem(EventHandler onClick)
    {
        return AddAction("Edit", _editIcon, Theme.LoginSlate900, onClick);
    }

    public ToolStripMenuItem AddDeleteItem(EventHandler onClick)
    {
        return AddAction("Delete", _deleteIcon, Theme.RoseText, onClick);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        ApplyRoundRegion();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        ApplyRoundRegion();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editIcon.Dispose();
            _deleteIcon.Dispose();
        }

        base.Dispose(disposing);
    }

    private ToolStripMenuItem AddAction(string text, Image icon, Color textColor, EventHandler onClick)
    {
        var item = new ToolStripMenuItem(text, icon, onClick)
        {
            AutoSize = true,
            ForeColor = textColor,
            Font = Font,
            Padding = new Padding(10, 8, 16, 8),
            ImageScaling = ToolStripItemImageScaling.None,
            TextAlign = ContentAlignment.MiddleLeft
        };
        Items.Add(item);
        return item;
    }

    private void ApplyRoundRegion()
    {
        if (Width <= 0 || Height <= 0)
        {
            return;
        }

        using var path = GraphicsHelper.CreateRoundedRectangle(new Rectangle(0, 0, Width, Height), 12);
        Region?.Dispose();
        Region = new Region(path);
    }

    private static Image CreateMenuIcon(Action<Graphics, Rectangle, Color> draw, Color color)
    {
        var bitmap = new Bitmap(16, 16);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);
        draw(graphics, new Rectangle(0, 0, 16, 16), color);
        return bitmap;
    }

    private sealed class ActionMenuRenderer : ToolStripProfessionalRenderer
    {
        public ActionMenuRenderer()
            : base(new ActionMenuColors())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var fill = new SolidBrush(Theme.White);
            e.Graphics.FillRectangle(fill, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using var pen = new Pen(Theme.LoginSlate200);
            GraphicsHelper.DrawRoundedRectangle(e.Graphics, pen, bounds, 12);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            using var fill = new SolidBrush(Theme.White);
            e.Graphics.FillRectangle(fill, e.AffectedBounds);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !e.Item.Pressed)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var bounds = new Rectangle(4, 2, e.Item.Width - 8, e.Item.Height - 4);
            var isDelete = string.Equals(e.Item.Text, "Delete", StringComparison.Ordinal);
            using var fill = new SolidBrush(isDelete ? Theme.RoseSoft : Theme.EmeraldTint);
            GraphicsHelper.FillRoundedRectangle(e.Graphics, fill, bounds, 8);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var isDelete = string.Equals(e.Item.Text, "Delete", StringComparison.Ordinal);
            e.TextColor = isDelete ? Theme.RoseText : Theme.LoginSlate900;
            e.TextFont = e.Item.Font ?? e.ToolStrip?.Font ?? SystemFonts.MenuFont;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            if (e.Image == null)
            {
                return;
            }

            var imageRect = e.ImageRectangle;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawImage(e.Image, imageRect);
        }
    }

    private sealed class ActionMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.White;
        public override Color MenuBorder => Theme.LoginSlate200;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => Theme.EmeraldTint;
        public override Color MenuItemSelectedGradientBegin => Theme.EmeraldTint;
        public override Color MenuItemSelectedGradientEnd => Theme.EmeraldTint;
        public override Color MenuItemPressedGradientBegin => Theme.EmeraldTint;
        public override Color MenuItemPressedGradientEnd => Theme.EmeraldTint;
        public override Color ImageMarginGradientBegin => Theme.White;
        public override Color ImageMarginGradientMiddle => Theme.White;
        public override Color ImageMarginGradientEnd => Theme.White;
        public override Color SeparatorDark => Theme.LoginSlate200;
        public override Color SeparatorLight => Theme.White;
    }
}
