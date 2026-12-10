using System.Text;
using System.Text.Json;
using LegacySqlClient.Models;

namespace LegacySqlClient.Services;

/// <summary>
/// Persists saved SQL queries as UTF-8 .sql files under %LocalAppData%\LegacySqlClient\Queries
/// along with connection metadata in _metadata.json.
/// </summary>
public sealed class QueryStore
{
    private static readonly char[] InvalidFileChars = Path.GetInvalidFileNameChars();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static string QueriesDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LegacySqlClient",
        "Queries");

    private static string MetadataFilePath => Path.Combine(QueriesDirectory, "_metadata.json");

    public List<SavedQueryInfo> ListQueries()
    {
        if (!Directory.Exists(QueriesDirectory))
        {
            return new List<SavedQueryInfo>();
        }

        Dictionary<string, QueryConnectionMetadata> metadata = LoadMetadata();
        var items = new List<SavedQueryInfo>();

        foreach (string filePath in Directory.EnumerateFiles(QueriesDirectory, "*.sql"))
        {
            try
            {
                string name = Path.GetFileNameWithoutExtension(filePath);
                string sql = File.ReadAllText(filePath, Encoding.UTF8);
                DateTime lastWrite = File.GetLastWriteTime(filePath);
                metadata.TryGetValue(name, out QueryConnectionMetadata? meta);

                items.Add(new SavedQueryInfo(
                    name,
                    sql,
                    lastWrite.ToString("yyyy-MM-dd HH:mm"),
                    meta?.ConnectionId,
                    meta?.ConnectionLabel,
                    meta?.ConnectionKind));
            }
            catch
            {
                // Skip unreadable query files.
            }
        }

        items.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return items;
    }

    public SavedQueryInfo SaveQuery(
        string name,
        string sql,
        string? connectionId = null,
        string? connectionLabel = null,
        string? connectionKind = null)
    {
        string safeName = SanitizeFileName(name);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            throw new ArgumentException("El nombre de la consulta no es válido.", nameof(name));
        }

        Directory.CreateDirectory(QueriesDirectory);
        string filePath = Path.Combine(QueriesDirectory, safeName + ".sql");
        File.WriteAllText(filePath, sql ?? string.Empty, Encoding.UTF8);
        DateTime lastWrite = File.GetLastWriteTime(filePath);

        Dictionary<string, QueryConnectionMetadata> metadata = LoadMetadata();
        if (!string.IsNullOrWhiteSpace(connectionLabel))
        {
            metadata[safeName] = new QueryConnectionMetadata(connectionId, connectionLabel, connectionKind);
            SaveMetadata(metadata);
        }
        else
        {
            metadata.TryGetValue(safeName, out QueryConnectionMetadata? existingMeta);
            connectionId = existingMeta?.ConnectionId;
            connectionLabel = existingMeta?.ConnectionLabel;
            connectionKind = existingMeta?.ConnectionKind;
        }

        return new SavedQueryInfo(
            safeName,
            sql ?? string.Empty,
            lastWrite.ToString("yyyy-MM-dd HH:mm"),
            connectionId,
            connectionLabel,
            connectionKind);
    }

    public bool DeleteQuery(string name)
    {
        string safeName = SanitizeFileName(name);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            return false;
        }

        string filePath = Path.Combine(QueriesDirectory, safeName + ".sql");
        if (!File.Exists(filePath))
        {
            return false;
        }

        File.Delete(filePath);

        Dictionary<string, QueryConnectionMetadata> metadata = LoadMetadata();
        if (metadata.Remove(safeName))
        {
            SaveMetadata(metadata);
        }

        return true;
    }

    private static Dictionary<string, QueryConnectionMetadata> LoadMetadata()
    {
        try
        {
            if (!File.Exists(MetadataFilePath))
            {
                return new Dictionary<string, QueryConnectionMetadata>(StringComparer.OrdinalIgnoreCase);
            }

            string json = File.ReadAllText(MetadataFilePath, Encoding.UTF8);
            var parsed = JsonSerializer.Deserialize<Dictionary<string, QueryConnectionMetadata>>(json, JsonOptions);
            return parsed is null
                ? new Dictionary<string, QueryConnectionMetadata>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, QueryConnectionMetadata>(parsed, StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new Dictionary<string, QueryConnectionMetadata>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static void SaveMetadata(Dictionary<string, QueryConnectionMetadata> metadata)
    {
        try
        {
            Directory.CreateDirectory(QueriesDirectory);
            string json = JsonSerializer.Serialize(metadata, JsonOptions);
            File.WriteAllText(MetadataFilePath, json, Encoding.UTF8);
        }
        catch
        {
            // Ignore metadata write errors so SQL file saving still succeeds.
        }
    }

    private static string SanitizeFileName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        string trimmed = name.Trim();
        if (trimmed.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[..^4].Trim();
        }

        var sb = new StringBuilder(trimmed.Length);
        foreach (char ch in trimmed)
        {
            sb.Append(Array.IndexOf(InvalidFileChars, ch) >= 0 ? '_' : ch);
        }

        return sb.ToString().Trim().Trim('.');
    }

    private sealed record QueryConnectionMetadata(
        string? ConnectionId,
        string? ConnectionLabel,
        string? ConnectionKind);
}
