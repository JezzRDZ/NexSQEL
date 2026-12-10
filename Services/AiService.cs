using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace LegacySqlClient.Services;

public sealed record AiChatMessage(string Role, string Content);

public static class SecretProtector
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DATA_BLOB
    {
        public int cbData;
        public IntPtr pbData;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(
        ref DATA_BLOB pDataIn,
        string? szDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out DATA_BLOB pDataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(
        ref DATA_BLOB pDataIn,
        IntPtr ppszDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out DATA_BLOB pDataOut);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LocalFree(IntPtr hMem);

    public static string? Protect(string? plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText))
            return null;

        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText.Trim());
        var dataIn = new DATA_BLOB
        {
            cbData = plainBytes.Length,
            pbData = Marshal.AllocHGlobal(plainBytes.Length)
        };

        try
        {
            Marshal.Copy(plainBytes, 0, dataIn.pbData, plainBytes.Length);
            if (!CryptProtectData(ref dataIn, "LegacySqlClient", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out DATA_BLOB dataOut))
                return Convert.ToBase64String(plainBytes);

            try
            {
                byte[] encrypted = new byte[dataOut.cbData];
                Marshal.Copy(dataOut.pbData, encrypted, 0, dataOut.cbData);
                return Convert.ToBase64String(encrypted);
            }
            finally
            {
                LocalFree(dataOut.pbData);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(dataIn.pbData);
        }
    }

    public static string Unprotect(string? encryptedBase64)
    {
        if (string.IsNullOrWhiteSpace(encryptedBase64))
            return string.Empty;

        try
        {
            byte[] encrypted = Convert.FromBase64String(encryptedBase64);
            var dataIn = new DATA_BLOB
            {
                cbData = encrypted.Length,
                pbData = Marshal.AllocHGlobal(encrypted.Length)
            };

            try
            {
                Marshal.Copy(encrypted, 0, dataIn.pbData, encrypted.Length);
                if (!CryptUnprotectData(ref dataIn, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out DATA_BLOB dataOut))
                    return string.Empty;

                try
                {
                    byte[] plainBytes = new byte[dataOut.cbData];
                    Marshal.Copy(dataOut.pbData, plainBytes, 0, dataOut.cbData);
                    return Encoding.UTF8.GetString(plainBytes);
                }
                finally
                {
                    LocalFree(dataOut.pbData);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(dataIn.pbData);
            }
        }
        catch
        {
            return string.Empty;
        }
    }
}

public sealed class AiService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(90)
    };

    public async Task<string> SendChatAsync(
        string provider,
        string apiKey,
        string model,
        string systemPrompt,
        IReadOnlyList<AiChatMessage> messages,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException($"No API token configured for {provider}. Open Settings → AI Settings to add your token.");

        if (string.Equals(provider, "claude", StringComparison.OrdinalIgnoreCase))
            return await SendClaudeAsync(apiKey.Trim(), model.Trim(), systemPrompt, messages, ct);

        return await SendGeminiAsync(apiKey.Trim(), model.Trim(), systemPrompt, messages, ct);
    }

    private static async Task<string> SendGeminiAsync(
        string apiKey,
        string model,
        string systemPrompt,
        IReadOnlyList<AiChatMessage> messages,
        CancellationToken ct)
    {
        string effectiveModel = string.IsNullOrWhiteSpace(model) ? "gemini-2.5-flash" : model;
        string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(effectiveModel)}:generateContent?key={Uri.EscapeDataString(apiKey)}";

        var contents = messages.Select(m => new
        {
            role = string.Equals(m.Role, "assistant", StringComparison.OrdinalIgnoreCase) ? "model" : "user",
            parts = new[] { new { text = m.Content } }
        }).ToArray();

        var payload = new
        {
            system_instruction = new { parts = new[] { new { text = systemPrompt } } },
            contents,
            generationConfig = new { temperature = 0.2 }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };

        using HttpResponseMessage resp = await Http.SendAsync(req, ct);
        string body = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Gemini API error ({(int)resp.StatusCode}): {ExtractErrorMessage(body)}");

        using JsonDocument doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("candidates", out var candidates) &&
            candidates.GetArrayLength() > 0 &&
            candidates[0].TryGetProperty("content", out var content) &&
            content.TryGetProperty("parts", out var parts) &&
            parts.GetArrayLength() > 0)
        {
            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var textProp))
                    sb.Append(textProp.GetString());
            }
            return sb.ToString();
        }

        throw new InvalidOperationException("Gemini returned an empty response.");
    }

    private static async Task<string> SendClaudeAsync(
        string apiKey,
        string model,
        string systemPrompt,
        IReadOnlyList<AiChatMessage> messages,
        CancellationToken ct)
    {
        string effectiveModel = string.IsNullOrWhiteSpace(model) ? "claude-sonnet-4-20250514" : model;
        const string url = "https://api.anthropic.com/v1/messages";

        var msgPayload = messages.Select(m => new
        {
            role = string.Equals(m.Role, "assistant", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user",
            content = m.Content
        }).ToArray();

        var payload = new
        {
            model = effectiveModel,
            max_tokens = 4096,
            system = systemPrompt,
            messages = msgPayload
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("x-api-key", apiKey);
        req.Headers.Add("anthropic-version", "2023-06-01");

        using HttpResponseMessage resp = await Http.SendAsync(req, ct);
        string body = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Claude API error ({(int)resp.StatusCode}): {ExtractErrorMessage(body)}");

        using JsonDocument doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("content", out var content) && content.GetArrayLength() > 0)
        {
            var sb = new StringBuilder();
            foreach (var block in content.EnumerateArray())
            {
                if (block.TryGetProperty("text", out var textProp))
                    sb.Append(textProp.GetString());
            }
            return sb.ToString();
        }

        throw new InvalidOperationException("Claude returned an empty response.");
    }

    private static string ExtractErrorMessage(string body)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg))
            {
                return msg.GetString() ?? body;
            }
        }
        catch
        {
        }
        return body.Length > 300 ? body[..300] + "..." : body;
    }
}
