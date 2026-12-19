namespace desktop_pos.Helpers;

public static class Theme
{
    public static readonly Color GreenDeep = Color.FromArgb(8, 72, 48);
    public static readonly Color GreenMid = Color.FromArgb(16, 122, 74);
    public static readonly Color GreenBright = Color.FromArgb(34, 168, 104);
    public static readonly Color GreenSoft = Color.FromArgb(232, 247, 239);
    public static readonly Color GreenButton = Color.FromArgb(18, 140, 86);
    public static readonly Color GreenButtonHover = Color.FromArgb(14, 118, 72);
    public static readonly Color GreenButtonPressed = Color.FromArgb(10, 96, 58);

    public static readonly Color White = Color.White;
    public static readonly Color Surface = Color.FromArgb(247, 250, 248);
    public static readonly Color CardBorder = Color.FromArgb(226, 234, 229);
    public static readonly Color InputBorder = Color.FromArgb(206, 218, 211);
    public static readonly Color InputFocus = Color.FromArgb(18, 140, 86);
    public static readonly Color TextPrimary = Color.FromArgb(22, 36, 30);
    public static readonly Color TextMuted = Color.FromArgb(98, 116, 107);
    public static readonly Color Danger = Color.FromArgb(185, 48, 48);
    public static readonly Color DangerSoft = Color.FromArgb(253, 236, 236);

    public static readonly Color LoginEmerald950 = Color.FromArgb(7, 54, 38);
    public static readonly Color LoginEmerald900 = Color.FromArgb(10, 77, 54);
    public static readonly Color LoginEmerald800 = Color.FromArgb(11, 85, 60);
    public static readonly Color LoginEmerald700 = Color.FromArgb(15, 107, 76);
    public static readonly Color LoginEmerald600 = Color.FromArgb(18, 128, 91);
    public static readonly Color LoginSlate900 = Color.FromArgb(15, 23, 42);
    public static readonly Color LoginSlate700 = Color.FromArgb(51, 65, 85);
    public static readonly Color LoginSlate600 = Color.FromArgb(71, 85, 105);
    public static readonly Color LoginSlate500 = Color.FromArgb(100, 116, 139);
    public static readonly Color LoginSlate400 = Color.FromArgb(148, 163, 184);
    public static readonly Color LoginSlate200 = Color.FromArgb(226, 232, 240);
    public static readonly Color LoginSlate100 = Color.FromArgb(241, 245, 249);
    public static readonly Color LoginRose500 = Color.FromArgb(244, 63, 94);
    public static readonly Color Workspace = Color.FromArgb(243, 245, 247);
    public static readonly Color Canvas = Color.FromArgb(248, 250, 252);
    public static readonly Color EmeraldSoft = Color.FromArgb(242, 249, 246);
    public static readonly Color EmeraldTint = Color.FromArgb(230, 244, 239);
    public static readonly Color RoseSoft = Color.FromArgb(255, 241, 242);
    public static readonly Color RoseText = Color.FromArgb(225, 29, 72);

    public static Font TitleFont => new("Segoe UI Semibold", 26f, FontStyle.Bold);
    public static Font HeadingFont => new("Segoe UI Semibold", 20f, FontStyle.Bold);
    public static Font BodyFont => new("Segoe UI", 10.5f, FontStyle.Regular);
    public static Font LabelFont => new("Segoe UI Semibold", 9.5f, FontStyle.Bold);
    public static Font ButtonFont => new("Segoe UI Semibold", 11.5f, FontStyle.Bold);
    public static Font BrandFont => new("Segoe UI Semibold", 28f, FontStyle.Bold);
}
