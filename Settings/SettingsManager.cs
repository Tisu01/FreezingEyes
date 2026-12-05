using System.Text.Json;

namespace FreezeEyes.Settings;

public sealed class SettingsManager
{
    private readonly string _settingsFile;

    public SettingsManager()
    {
        _settingsFile =
            Path.Combine(
                AppContext.BaseDirectory,
                "appsettings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsFile))
            {
                AppSettings defaults =
                    CreateDefault();

                Save(defaults);

                return defaults;
            }

            string json =
                File.ReadAllText(
                    _settingsFile);

            AppSettings? settings =
                JsonSerializer.Deserialize<AppSettings>(
                    json);

            return settings ??
                   CreateDefault();
        }
        catch
        {
            return CreateDefault();
        }
    }

    public void Save(
        AppSettings settings)
    {
        JsonSerializerOptions options =
            new JsonSerializerOptions
            {
                WriteIndented = true
            };

        string json =
            JsonSerializer.Serialize(
                settings,
                options);

        File.WriteAllText(
            _settingsFile,
            json);
    }

    private static AppSettings CreateDefault()
    {
        return new AppSettings
        {
            FreezeTrigger =
            {
                Button =
                    Input.TriggerMouseButton.Left,

                ClickCount = 4,

                TimeWindowMs = 1500,

                CooldownMs = 3000
            },

            StartMinimized = false,

            EnableHistory = true
        };
    }
}