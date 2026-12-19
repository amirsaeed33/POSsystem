using desktop_pos.Forms;
using desktop_pos.Services;

namespace desktop_pos
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            using var mutex = new Mutex(true, @"Local\SmartPos.DesktopPos", out var createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "SmartPos is already running. Close the open window before starting it again.",
                    "SmartPos",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            ApplicationConfiguration.Initialize();
            AppConfig.Load();
            Application.Run(new LoginForm());
        }
    }
}
