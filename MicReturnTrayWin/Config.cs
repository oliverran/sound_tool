using System.Text.Json;

internal sealed class Config
{
    public bool Enabled { get; set; } = false;
    public double ThresholdDb { get; set; } = -25;
    public int CooldownMs { get; set; } = 500;
    public int DeviceNumber { get; set; } = -1;
}

internal static class ConfigStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true
    };

    public static string ConfigPath
    {
        get
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MicReturnTrayWin");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "config.json");
        }
    }

    public static Config Load()
    {
        try
        {
            var path = ConfigPath;
            if (!File.Exists(path))
                return new Config();
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<Config>(json, Options) ?? new Config();
        }
        catch
        {
            return new Config();
        }
    }

    public static void Save(Config config)
    {
        var json = JsonSerializer.Serialize(config, Options);
        File.WriteAllText(ConfigPath, json);
    }
}

