using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Widgets.Shell.Weather;

public sealed record WeatherUserSettings(
    string LocationName = "Tallinn",
    double Latitude = 59.4370,
    double Longitude = 24.7536,
    string? ProtectedApiKeyBase64 = null);

public sealed class WeatherSettingsStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("DesktopWidgets.Weather.v1");

    private readonly string _filePath;

    public WeatherSettingsStore(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DesktopWidgets",
            "weather-settings.json");
    }

    public WeatherUserSettings Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return new WeatherUserSettings();

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<WeatherUserSettings>(json) ?? new WeatherUserSettings();
        }
        catch
        {
            return new WeatherUserSettings();
        }
    }

    public void Save(WeatherUserSettings settings)
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var tempPath = _filePath + ".tmp";
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _filePath, overwrite: true);
    }

    public static string? ProtectApiKey(string? plainKey)
    {
        if (string.IsNullOrWhiteSpace(plainKey))
            return null;

        var bytes = Encoding.UTF8.GetBytes(plainKey.Trim());
        var protectedBytes = ProtectedData.Protect(bytes, Entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    public static string? UnprotectApiKey(string? protectedBase64)
    {
        if (string.IsNullOrWhiteSpace(protectedBase64))
            return null;

        try
        {
            var bytes = Convert.FromBase64String(protectedBase64);
            var plainBytes = ProtectedData.Unprotect(bytes, Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return null;
        }
    }
}