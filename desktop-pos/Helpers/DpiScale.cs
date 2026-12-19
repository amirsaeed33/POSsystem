namespace desktop_pos.Helpers;

public static class DpiScale
{
    public static float Factor(Control control)
    {
        return Math.Max(1f, control.DeviceDpi / 96f);
    }

    public static int Px(Control control, int value)
    {
        return (int)Math.Round(value * Factor(control));
    }
}
