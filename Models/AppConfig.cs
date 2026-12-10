using System.Text.Json;
using System.Text.Json.Serialization;

namespace LegacySqlClient.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConnectionKind
{
    OleDbUdl,
    SqlClient
}

public sealed class ConnectionProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public ConnectionKind Kind { get; set; } = ConnectionKind.OleDbUdl;

    public string? UdlPath { get; set; }

    public string? Server { get; set; }
    public string? Database { get; set; }
    public bool IntegratedSecurity { get; set; }
    public string? UserId { get; set; }
    public string? Password { get; set; }
    public bool TrustServerCertificate { get; set; } = true;
    public bool Encrypt { get; set; }

    public DateTime LastUsedUtc { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public string DisplayLabel => Kind == ConnectionKind.OleDbUdl
        ? $"[UDL] {Name}"
        : $"[SQL] {Name}";

    [JsonIgnore]
    public string DetailSummary => Kind == ConnectionKind.OleDbUdl
        ? (UdlPath ?? Name)
        : $"{Server}{(string.IsNullOrWhiteSpace(Database) ? string.Empty : $" · {Database}")}";
}

/// <summary>
/// Persisted local configuration for LegacySqlClient.
/// </summary>
public sealed class AppConfig
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string? LastUdlPath { get; set; }
    public string? LastConnectionId { get; set; }
    public string Theme { get; set; } = "dark";
    public string AccentColor { get; set; } = "default";
    public int EditorFontSize { get; set; } = 14;
    public string AiProvider { get; set; } = "gemini";
    public string GeminiModel { get; set; } = "gemini-2.5-flash";
    public string ClaudeModel { get; set; } = "claude-sonnet-4-20250514";
    public string? GeminiApiKeyEncrypted { get; set; }
    public string? ClaudeApiKeyEncrypted { get; set; }
    public int? WindowWidth { get; set; }
    public int? WindowHeight { get; set; }
    public int? WindowX { get; set; }
    public int? WindowY { get; set; }
    public bool WindowMaximized { get; set; }
    public List<ConnectionProfile> RecentConnections { get; set; } = new();

    public static string ConfigFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LegacySqlClient",
        "config.json");

    public static AppConfig Load()
    {
        try
        {
            if (!File.Exists(ConfigFilePath))
            {
                return new AppConfig();
            }

            string json = File.ReadAllText(ConfigFilePath);
            AppConfig config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
            config.RecentConnections ??= new List<ConnectionProfile>();

            if (config.RecentConnections.Count == 0 && !string.IsNullOrWhiteSpace(config.LastUdlPath))
            {
                var migrated = CreateUdlProfile(config.LastUdlPath);
                config.RecentConnections.Add(migrated);
                config.LastConnectionId = migrated.Id;
            }

            return config;
        }
        catch
        {
            return new AppConfig();
        }
    }

    public static void Save(AppConfig config)
    {
        string? directory = Path.GetDirectoryName(ConfigFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(ConfigFilePath, json);
    }

    public static ConnectionProfile CreateUdlProfile(string udlPath)
    {
        return new ConnectionProfile
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = Path.GetFileName(udlPath),
            Kind = ConnectionKind.OleDbUdl,
            UdlPath = udlPath,
            LastUsedUtc = DateTime.UtcNow
        };
    }

    public ConnectionProfile? GetActiveConnection()
    {
        if (!string.IsNullOrWhiteSpace(LastConnectionId))
        {
            var match = RecentConnections.FirstOrDefault(
                c => string.Equals(c.Id, LastConnectionId, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        return RecentConnections.FirstOrDefault();
    }

    public ConnectionProfile UpsertRecentConnection(ConnectionProfile profile, int maxItems = 15)
    {
        ConnectionProfile? existing = RecentConnections.FirstOrDefault(c => MatchesProfile(c, profile));
        if (existing is not null)
        {
            profile.Id = existing.Id;
            RecentConnections.Remove(existing);
        }
        else if (string.IsNullOrWhiteSpace(profile.Id))
        {
            profile.Id = Guid.NewGuid().ToString("N");
        }

        profile.LastUsedUtc = DateTime.UtcNow;
        RecentConnections.Insert(0, profile);

        if (RecentConnections.Count > maxItems)
        {
            RecentConnections.RemoveRange(maxItems, RecentConnections.Count - maxItems);
        }

        LastConnectionId = profile.Id;
        if (profile.Kind == ConnectionKind.OleDbUdl && !string.IsNullOrWhiteSpace(profile.UdlPath))
        {
            LastUdlPath = profile.UdlPath;
        }

        return profile;
    }

    private static bool MatchesProfile(ConnectionProfile existing, ConnectionProfile incoming)
    {
        if (!string.IsNullOrWhiteSpace(incoming.Id) &&
            string.Equals(existing.Id, incoming.Id, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (existing.Kind != incoming.Kind)
        {
            return false;
        }

        if (incoming.Kind == ConnectionKind.OleDbUdl)
        {
            return !string.IsNullOrWhiteSpace(existing.UdlPath) &&
                   !string.IsNullOrWhiteSpace(incoming.UdlPath) &&
                   string.Equals(existing.UdlPath, incoming.UdlPath, StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(existing.Server?.Trim(), incoming.Server?.Trim(), StringComparison.OrdinalIgnoreCase) &&
               existing.IntegratedSecurity == incoming.IntegratedSecurity &&
               (existing.IntegratedSecurity ||
                string.Equals(existing.UserId?.Trim(), incoming.UserId?.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
