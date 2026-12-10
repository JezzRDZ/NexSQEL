using System.Diagnostics;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;

namespace LegacySqlClient.Services;

public sealed record UpdateCheckResult(
    bool UpdateAvailable,
    string CurrentVersion,
    string LatestVersion,
    string? DownloadUrl,
    string? ReleaseUrl,
    string? ReleaseNotes,
    string? Error);

public sealed class UpdateService
{
    private const string RepoOwner = "JezzRDZ";
    private const string RepoName = "NexSQEL";
    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20)
        };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("NexSQEL", GetCurrentVersionString()));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    public static string GetCurrentVersionString()
    {
        Version? v = Assembly.GetExecutingAssembly().GetName().Version;
        if (v is null) return "1.0.0";
        return $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}";
    }

    public async Task<UpdateCheckResult> CheckForUpdateAsync(CancellationToken ct = default)
    {
        string currentStr = GetCurrentVersionString();
        try
        {
            string url = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";
            using HttpResponseMessage response = await Http.GetAsync(url, ct);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return new UpdateCheckResult(false, currentStr, currentStr, null, null, null, "No published releases found yet.");
            }

            response.EnsureSuccessStatusCode();
            string json = await response.Content.ReadAsStringAsync(ct);
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            string tagName = root.TryGetProperty("tag_name", out var tagProp)
                ? (tagProp.GetString() ?? string.Empty).Trim()
                : string.Empty;
            string latestClean = tagName.TrimStart('v', 'V');

            string? htmlUrl = root.TryGetProperty("html_url", out var htmlProp) ? htmlProp.GetString() : null;
            string? body = root.TryGetProperty("body", out var bodyProp) ? bodyProp.GetString() : null;

            string? downloadUrl = null;
            if (root.TryGetProperty("assets", out var assetsProp) && assetsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement asset in assetsProp.EnumerateArray())
                {
                    string assetName = asset.TryGetProperty("name", out var nameProp)
                        ? (nameProp.GetString() ?? string.Empty)
                        : string.Empty;
                    if (assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.TryGetProperty("browser_download_url", out var dlProp)
                            ? dlProp.GetString()
                            : null;
                        if (assetName.Contains("Setup", StringComparison.OrdinalIgnoreCase))
                        {
                            break;
                        }
                    }
                }
            }

            bool isNewer = IsVersionNewer(currentStr, latestClean);
            return new UpdateCheckResult(
                isNewer,
                currentStr,
                string.IsNullOrWhiteSpace(latestClean) ? currentStr : latestClean,
                downloadUrl,
                htmlUrl,
                body,
                null);
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(false, currentStr, currentStr, null, null, null, ex.Message);
        }
    }

    public async Task<string> DownloadInstallerAsync(
        string downloadUrl,
        string version,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        string safeVersion = string.Concat(version.Where(c => char.IsLetterOrDigit(c) || c == '.' || c == '-'));
        if (string.IsNullOrWhiteSpace(safeVersion)) safeVersion = "latest";

        string tempPath = Path.Combine(Path.GetTempPath(), $"NexSQEL-Setup-{safeVersion}.exe");

        using var dlClient = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        dlClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("NexSQEL", GetCurrentVersionString()));

        using HttpResponseMessage response = await dlClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        long? totalBytes = response.Content.Headers.ContentLength;
        await using Stream contentStream = await response.Content.ReadAsStreamAsync(ct);
        await using var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);

        byte[] buffer = new byte[81920];
        long totalRead = 0;
        int lastPercent = -1;
        int bytesRead;

        while ((bytesRead = await contentStream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
            totalRead += bytesRead;

            if (totalBytes.HasValue && totalBytes.Value > 0 && progress is not null)
            {
                int percent = (int)Math.Clamp((totalRead * 100L) / totalBytes.Value, 0, 100);
                if (percent != lastPercent)
                {
                    lastPercent = percent;
                    progress.Report(percent);
                }
            }
        }

        return tempPath;
    }

    public static void LaunchInstallerAndExit(string installerPath)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = installerPath,
            Arguments = "/SILENT /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS",
            UseShellExecute = true
        });
    }

    private static bool IsVersionNewer(string currentStr, string latestStr)
    {
        if (!Version.TryParse(NormalizeVersion(currentStr), out Version? current)) return false;
        if (!Version.TryParse(NormalizeVersion(latestStr), out Version? latest)) return false;
        return latest > current;
    }

    private static string NormalizeVersion(string v)
    {
        string clean = v.Trim().TrimStart('v', 'V');
        int dash = clean.IndexOf('-');
        if (dash > 0) clean = clean[..dash];
        int dots = clean.Count(c => c == '.');
        if (dots == 0) return $"{clean}.0.0";
        if (dots == 1) return $"{clean}.0";
        return clean;
    }
}
