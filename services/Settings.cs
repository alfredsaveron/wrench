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
    public IReadOnlyList<PresetItem> Presets { get; } = CreateDefaultPresets();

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

            loaded.Hotkey = string.IsNullOrWhiteSpace(loaded.Hotkey) ? "F8" : loaded.Hotkey.Trim();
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
        Hotkey = "F8"
    };

    private static List<PresetItem> CreateDefaultPresets() =>
    [
            new PresetItem
            {
                Label = "Autofarm",
                Texts =
                [
                    "Using an automated farming bot",
                    "Autofarming with a macro tool",
                    "Running an autofarm script",
                    "Automated block farming bot",
                    "Botting and breaking blocks",
                    "AFK autofarming with a bot"
                ]
            },
            new PresetItem
            {
                Label = "Spam",
                Texts =
                [
                    "Flooding chat with a spam bot",
                    "Using an automated chat bot",
                    "Repeatedly spamming world chat",
                    "Running a chat spam script",
                    "Spamming links in world chat",
                    "Nonstop automated chat spam"
                ]
            },
            new PresetItem
            {
                Label = "Casino",
                Texts =
                [
                    "Hosting an illegal casino game",
                    "Running a gambling world",
                    "Operating an illegal casino",
                    "Hosting illegal betting games",
                    "Running a csn world",
                    "Illegal casino with WL bets"
                ]
            },
            new PresetItem
            {
                Label = "Scam",
                Texts =
                [
                    "Attempting to scam in trade",
                    "Sharing fake phishing links",
                    "Trying to steal account info",
                    "Scamming players in this world",
                    "Trade scam",
                    "Fake middleman trade scam"
                ]
            },
            new PresetItem
            {
                Label = "Hacking",
                Texts =
                [
                    "Using a hack tool",
                    "Using speed or fly hacks",
                    "Exploiting with a cheat client",
                    "Cheating with modified client",
                    "Noclipping through world",
                    "Using 3rd party hack"
                ]
            },
            new PresetItem
            {
                Label = "Real Money Trading",
                Texts =
                [
                    "Selling in-game items for cash",
                    "Advertising real money trades",
                    "Buying or selling for real money",
                    "Illegal real money trading",
                    "Selling DLs for cash",
                    "Buying DLs with real money"
                ]
            },
            new PresetItem
            {
                Label = "Harassment",
                Texts =
                [
                    "Harassing players in chat",
                    "Abusive language and insults",
                    "Targeted player harassment",
                    "Repeatedly insulting players",
                    "Toxic behavior in world chat",
                    "Harassing other players"
                ]
            }
        ];
}
