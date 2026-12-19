using System.Drawing.Drawing2D;

namespace desktop_pos.Helpers;

public static class GraphicsHelper
{
    public static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRoundedRectangle(Graphics graphics, Brush brush, Rectangle bounds, int radius)
    {
        using var path = CreateRoundedRectangle(bounds, radius);
        graphics.FillPath(brush, path);
    }

    public static void DrawRoundedRectangle(Graphics graphics, Pen pen, Rectangle bounds, int radius)
    {
        using var path = CreateRoundedRectangle(bounds, radius);
        graphics.DrawPath(pen, path);
    }

    public static void DrawUserIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var head = new Rectangle(bounds.X + bounds.Width / 4, bounds.Y + 1, bounds.Width / 2, bounds.Height / 2 - 1);
        graphics.DrawEllipse(pen, head);
        graphics.DrawArc(pen, bounds.X + 2, bounds.Y + bounds.Height / 2, bounds.Width - 4, bounds.Height / 2, 200, 140);
    }

    public static void DrawLockIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var body = new Rectangle(bounds.X + 2, bounds.Y + bounds.Height / 2 - 1, bounds.Width - 4, bounds.Height / 2 - 1);
        DrawRoundedRectangle(graphics, pen, body, 3);
        graphics.DrawArc(pen, bounds.X + 5, bounds.Y + 1, bounds.Width - 10, bounds.Height / 2, 180, 180);
    }

    public static void DrawEyeIcon(Graphics graphics, Rectangle bounds, Color color, bool hidden)
    {
        using var pen = new Pen(color, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        graphics.DrawEllipse(pen, bounds.X + 1, bounds.Y + bounds.Height / 3, bounds.Width - 2, bounds.Height / 3);
        graphics.DrawEllipse(pen, bounds.X + bounds.Width / 2 - 2, bounds.Y + bounds.Height / 2 - 2, 4, 4);
        if (hidden)
        {
            graphics.DrawLine(pen, bounds.X + 2, bounds.Bottom - 3, bounds.Right - 2, bounds.Y + 3);
        }
    }

    public static void DrawBoltIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        var points = new[]
        {
            new Point(bounds.X + bounds.Width / 2 + 1, bounds.Y + 2),
            new Point(bounds.X + 4, bounds.Y + bounds.Height / 2 + 1),
            new Point(bounds.X + bounds.Width / 2 - 1, bounds.Y + bounds.Height / 2 + 1),
            new Point(bounds.X + bounds.Width / 2 - 2, bounds.Bottom - 2),
            new Point(bounds.Right - 4, bounds.Y + bounds.Height / 2 - 1),
            new Point(bounds.X + bounds.Width / 2 + 1, bounds.Y + bounds.Height / 2 - 1)
        };
        graphics.DrawLines(pen, points);
    }

    public static void DrawShieldIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var path = new GraphicsPath();
        path.AddLine(bounds.X + bounds.Width / 2, bounds.Y + 2, bounds.Right - 3, bounds.Y + 6);
        path.AddLine(bounds.Right - 3, bounds.Y + 6, bounds.Right - 3, bounds.Y + bounds.Height / 2);
        path.AddBezier(
            bounds.Right - 3,
            bounds.Y + bounds.Height / 2,
            bounds.Right - 4,
            bounds.Bottom - 6,
            bounds.X + bounds.Width / 2,
            bounds.Bottom - 2,
            bounds.X + bounds.Width / 2,
            bounds.Bottom - 2);
        path.AddBezier(
            bounds.X + bounds.Width / 2,
            bounds.Bottom - 2,
            bounds.X + 4,
            bounds.Bottom - 6,
            bounds.X + 3,
            bounds.Y + bounds.Height / 2,
            bounds.X + 3,
            bounds.Y + bounds.Height / 2);
        path.AddLine(bounds.X + 3, bounds.Y + bounds.Height / 2, bounds.X + 3, bounds.Y + 6);
        path.CloseFigure();
        graphics.DrawPath(pen, path);
        graphics.DrawLines(pen, new[]
        {
            new Point(bounds.X + 6, bounds.Y + bounds.Height / 2),
            new Point(bounds.X + bounds.Width / 2 - 1, bounds.Y + bounds.Height / 2 + 4),
            new Point(bounds.Right - 6, bounds.Y + bounds.Height / 2 - 3)
        });
    }

    public static void DrawStoreIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        graphics.DrawLine(pen, bounds.X + 2, bounds.Bottom - 3, bounds.Right - 2, bounds.Bottom - 3);
        graphics.DrawLine(pen, bounds.X + 4, bounds.Bottom - 3, bounds.X + 4, bounds.Y + 8);
        graphics.DrawLine(pen, bounds.Right - 4, bounds.Bottom - 3, bounds.Right - 4, bounds.Y + 8);
        graphics.DrawLine(pen, bounds.X + 4, bounds.Y + 8, bounds.X + bounds.Width / 2, bounds.Y + 3);
        graphics.DrawLine(pen, bounds.Right - 4, bounds.Y + 8, bounds.X + bounds.Width / 2, bounds.Y + 3);
        graphics.DrawRectangle(pen, bounds.X + bounds.Width / 2 - 3, bounds.Bottom - 10, 6, 7);
    }

    public static void DrawMenuIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var left = bounds.X + 2;
        var right = bounds.Right - 2;
        graphics.DrawLine(pen, left, bounds.Y + 5, right, bounds.Y + 5);
        graphics.DrawLine(pen, left, bounds.Y + bounds.Height / 2, right, bounds.Y + bounds.Height / 2);
        graphics.DrawLine(pen, left, bounds.Bottom - 5, bounds.X + bounds.Width / 2 + 2, bounds.Bottom - 5);
    }

    public static void DrawGridIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.7f);
        var gap = 3;
        var size = (Math.Min(bounds.Width, bounds.Height) - gap) / 2;
        graphics.DrawRectangle(pen, bounds.X, bounds.Y, size, size);
        graphics.DrawRectangle(pen, bounds.X + size + gap, bounds.Y, size, size);
        graphics.DrawRectangle(pen, bounds.X, bounds.Y + size + gap, size, size);
        graphics.DrawRectangle(pen, bounds.X + size + gap, bounds.Y + size + gap, size, size);
    }

    public static void DrawBoxIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.6f) { LineJoin = LineJoin.Round };
        var midX = bounds.X + bounds.Width / 2;
        graphics.DrawLine(pen, bounds.X + 2, bounds.Y + 6, midX, bounds.Y + 2);
        graphics.DrawLine(pen, bounds.Right - 2, bounds.Y + 6, midX, bounds.Y + 2);
        graphics.DrawLine(pen, bounds.X + 2, bounds.Y + 6, bounds.X + 2, bounds.Bottom - 4);
        graphics.DrawLine(pen, bounds.Right - 2, bounds.Y + 6, bounds.Right - 2, bounds.Bottom - 4);
        graphics.DrawLine(pen, bounds.X + 2, bounds.Bottom - 4, midX, bounds.Bottom - 1);
        graphics.DrawLine(pen, bounds.Right - 2, bounds.Bottom - 4, midX, bounds.Bottom - 1);
        graphics.DrawLine(pen, midX, bounds.Y + 2, midX, bounds.Bottom - 1);
        graphics.DrawLine(pen, bounds.X + 2, bounds.Y + 6, midX, bounds.Y + 10);
        graphics.DrawLine(pen, bounds.Right - 2, bounds.Y + 6, midX, bounds.Y + 10);
    }

    public static void DrawSearchIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        graphics.DrawEllipse(pen, bounds.X + 1, bounds.Y + 1, bounds.Width - 7, bounds.Height - 7);
        graphics.DrawLine(pen, bounds.Right - 6, bounds.Bottom - 6, bounds.Right - 1, bounds.Bottom - 1);
    }

    public static void DrawCartIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        graphics.DrawLine(pen, bounds.X + 1, bounds.Y + 3, bounds.X + 5, bounds.Y + 3);
        graphics.DrawLine(pen, bounds.X + 5, bounds.Y + 3, bounds.X + 8, bounds.Bottom - 8);
        graphics.DrawLine(pen, bounds.X + 8, bounds.Bottom - 8, bounds.Right - 3, bounds.Bottom - 8);
        graphics.DrawLine(pen, bounds.X + 7, bounds.Y + 7, bounds.Right - 2, bounds.Y + 7);
        graphics.DrawLine(pen, bounds.Right - 2, bounds.Y + 7, bounds.Right - 5, bounds.Bottom - 8);
        graphics.DrawEllipse(pen, bounds.X + 8, bounds.Bottom - 6, 4, 4);
        graphics.DrawEllipse(pen, bounds.Right - 9, bounds.Bottom - 6, 4, 4);
    }

    public static void DrawBookIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.6f) { LineJoin = LineJoin.Round };
        var mid = bounds.X + bounds.Width / 2;
        graphics.DrawLine(pen, mid, bounds.Y + 3, mid, bounds.Bottom - 2);
        graphics.DrawLines(pen, new[]
        {
            new Point(mid, bounds.Y + 4),
            new Point(bounds.X + 2, bounds.Y + 2),
            new Point(bounds.X + 2, bounds.Bottom - 4),
            new Point(mid, bounds.Bottom - 2)
        });
        graphics.DrawLines(pen, new[]
        {
            new Point(mid, bounds.Y + 4),
            new Point(bounds.Right - 2, bounds.Y + 2),
            new Point(bounds.Right - 2, bounds.Bottom - 4),
            new Point(mid, bounds.Bottom - 2)
        });
    }

    public static void DrawPlusIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var midX = bounds.X + bounds.Width / 2;
        var midY = bounds.Y + bounds.Height / 2;
        graphics.DrawLine(pen, midX, bounds.Y + 2, midX, bounds.Bottom - 2);
        graphics.DrawLine(pen, bounds.X + 2, midY, bounds.Right - 2, midY);
    }

    public static void DrawPencilIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        graphics.DrawLine(pen, bounds.X + 3, bounds.Bottom - 4, bounds.Right - 4, bounds.Y + 3);
        graphics.DrawLine(pen, bounds.X + 3, bounds.Bottom - 4, bounds.X + 6, bounds.Bottom - 2);
        graphics.DrawLine(pen, bounds.X + 6, bounds.Bottom - 2, bounds.Right - 2, bounds.Y + 5);
        graphics.DrawLine(pen, bounds.Right - 4, bounds.Y + 3, bounds.Right - 2, bounds.Y + 5);
    }

    public static void DrawTrashIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        graphics.DrawLine(pen, bounds.X + 3, bounds.Y + 5, bounds.Right - 3, bounds.Y + 5);
        graphics.DrawLine(pen, bounds.X + 6, bounds.Y + 5, bounds.X + 6, bounds.Y + 3);
        graphics.DrawLine(pen, bounds.Right - 6, bounds.Y + 5, bounds.Right - 6, bounds.Y + 3);
        graphics.DrawLine(pen, bounds.X + 5, bounds.Y + 3, bounds.Right - 5, bounds.Y + 3);
        graphics.DrawRectangle(pen, bounds.X + 4, bounds.Y + 6, bounds.Width - 8, bounds.Height - 8);
        graphics.DrawLine(pen, bounds.X + bounds.Width / 2 - 2, bounds.Y + 8, bounds.X + bounds.Width / 2 - 2, bounds.Bottom - 4);
        graphics.DrawLine(pen, bounds.X + bounds.Width / 2 + 2, bounds.Y + 8, bounds.X + bounds.Width / 2 + 2, bounds.Bottom - 4);
    }

    public static void DrawMoreIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var brush = new SolidBrush(color);
        var size = Math.Max(3, bounds.Width / 6);
        var midX = bounds.X + (bounds.Width - size) / 2;
        var gap = Math.Max(3, bounds.Height / 5);
        var top = bounds.Y + (bounds.Height - ((size * 3) + (gap * 2))) / 2;
        graphics.FillEllipse(brush, midX, top, size, size);
        graphics.FillEllipse(brush, midX, top + size + gap, size, size);
        graphics.FillEllipse(brush, midX, top + ((size + gap) * 2), size, size);
    }

    public static void DrawCheckIcon(Graphics graphics, Rectangle bounds, Color color)
    {
        using var pen = new Pen(color, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        graphics.DrawLines(pen, new[]
        {
            new Point(bounds.X + 2, bounds.Y + bounds.Height / 2),
            new Point(bounds.X + bounds.Width / 2 - 1, bounds.Bottom - 3),
            new Point(bounds.Right - 2, bounds.Y + 3)
        });
    }
}
