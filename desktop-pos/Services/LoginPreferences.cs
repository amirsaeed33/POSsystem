using System.Text.Json;
using desktop_pos.Helpers;

namespace desktop_pos.Services;

public static class LoginPreferences
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SmartPos",
        "desktop-login.json");

    public static string? LoadRememberedUserName()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            var json = File.ReadAllText(FilePath);
            var saved = JsonSerializer.Deserialize<SavedLogin>(json, JsonDefaults.Options);
            return string.IsNullOrWhiteSpace(saved?.UserName) ? null : saved.UserName.Trim();
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static void SaveRememberedUserName(string userName, bool remember)
    {
        try
        {
            var directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (!remember || string.IsNullOrWhiteSpace(userName))
            {
                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                }

                return;
            }

            var json = JsonSerializer.Serialize(new SavedLogin { UserName = userName.Trim() }, JsonDefaults.Options);
            File.WriteAllText(FilePath, json);
        }
        catch (Exception)
        {
            // Remembering the username is optional and must not block sign-in.
        }
    }

    private sealed class SavedLogin
    {
        public string? UserName { get; set; }
    }
}
