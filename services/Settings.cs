using System.Text.Json;
using Wrench.Models;

namespace Wrench.Services;

public sealed class ConfigManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public string ConfigPath { get; }
    public AppConfig Config { get; private set; }

    public ConfigManager()
    {
        ConfigPath = Path.Combine(AppContext.BaseDirectory, "config.json");
        Config = LoadOrCreate();
    }

    public AppConfig Reload()
    {
        Config = LoadOrCreate();
        return Config;
    }

    private AppConfig LoadOrCreate()
    {
        if (!File.Exists(ConfigPath))
        {
            var defaultConfig = CreateDefaultConfig();
            Save(defaultConfig);
            return defaultConfig;
        }

        try
        {
            string json = File.ReadAllText(ConfigPath);
            var loaded = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
            if (loaded is null)
            {
                var fallback = CreateDefaultConfig();
                Save(fallback);
                return fallback;
            }

            loaded.TypingDelayMs = Math.Clamp(loaded.TypingDelayMs, 0, 500);
            loaded.Hotkey = string.IsNullOrWhiteSpace(loaded.Hotkey) ? "F8" : loaded.Hotkey.Trim();
            loaded.OnlyTargetProcess ??= string.Empty;
            loaded.Presets ??= [];
            return loaded;
        }
        catch
        {
            return CreateDefaultConfig();
        }
    }

    public void Save()
    {
        Save(Config);
    }

    private void Save(AppConfig config)
    {
        string json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }

    private static AppConfig CreateDefaultConfig() => new()
    {
        Hotkey = "F8",
        TypingDelayMs = 35,
        OnlyTargetProcess = string.Empty,
        Presets =
        [
            new PresetItem
            {
                Label = "Autofarm",
                Texts =
                [
                    "Autofarming with bot",
                    "Using autofarm macro",
                    "Automated farming bot",
                    "Botting and autofarming"
                ]
            },
            new PresetItem
            {
                Label = "Spam Bot",
                Texts =
                [
                    "Chat spam bot",
                    "Flooding chat with bot",
                    "Automated spam bot",
                    "Spamming world chat"
                ]
            },
            new PresetItem
            {
                Label = "Casino",
                Texts =
                [
                    "Illegal casino hosting",
                    "Running casino game",
                    "Hosting gambling world",
                    "Illegal casino world"
                ]
            },
            new PresetItem
            {
                Label = "Scam / Phishing",
                Texts =
                [
                    "Trade scamming players",
                    "Phishing account info",
                    "Fake link / phishing",
                    "Scamming in trade"
                ]
            },
            new PresetItem
            {
                Label = "Hacking",
                Texts =
                [
                    "Using third-party cheat",
                    "Speed / fly hacking",
                    "Exploiting game client",
                    "Using hack tool"
                ]
            },
            new PresetItem
            {
                Label = "Real Money Trading",
                Texts =
                [
                    "Real money trading (RMT)",
                    "Selling items for cash",
                    "Illegal RMT advertisement",
                    "Buying/selling for real money"
                ]
            },
            new PresetItem
            {
                Label = "Harassment",
                Texts =
                [
                    "Harassing other players",
                    "Toxic behavior / insults",
                    "Verbal abuse in chat",
                    "Targeted harassment"
                ]
            }
        ]
    };
}
