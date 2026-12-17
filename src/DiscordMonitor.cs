using System.Net;
using System.Text;
using System.Text.Json;

namespace Exadious.Notifier;

internal sealed record Display(string Name, string Bots, string Plugins);
internal sealed class DiscordMonitor(HttpClient http, string folder) {
    private readonly SemaphoreSlim gate = new(1,1);
    private string? currentPath, messageId;
    private DateTime retryAfter;
    internal volatile string Status = "wartet";

    internal static string Limit(string text, int length) {
        if (text.Length <= length) return text;
        int n = length - 1;
        if (char.IsHighSurrogate(text[n-1])) n--;
        return text[..n] + "…";
    }

    internal static byte[] Payload(Display display, bool create) {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer)) {
            json.WriteStartObject();
            if (create) json.WriteString("username","ASF Monitor");
            json.WriteStartObject("allowed_mentions");
            json.WriteStartArray("parse"); json.WriteEndArray(); json.WriteEndObject();
            json.WriteStartArray("embeds");
            json.WriteStartObject();
            json.WriteNumber("color",0x00DBEB);
            json.WriteString("title", Limit("🤖 ASF-Bot | " + display.Name, 256));
            json.WriteStartArray("fields");
            void Field(string name, string value) {
                json.WriteStartObject();
                json.WriteString("name", name);
                json.WriteString("value", Limit(value, 1024));
                json.WriteEndObject();
            }
            Field("📡 Bot-Status", display.Bots);
            Field("🧩 Installierte Plugins", display.Plugins);
            json.WriteEndArray();
            json.WriteStartObject("footer");
            json.WriteString("text","🟢 Aktuell • 🟡 Neues Update • 🔴 Fehler • ⚪ Ungeprüft");
            json.WriteEndObject();
            json.WriteString("timestamp", DateTimeOffset.UtcNow);
            json.WriteEndObject();
            json.WriteEndArray();
            json.WriteEndObject();
        }
        return buffer.ToArray();
    }

    private static bool ValidId(string? id) => ulong.TryParse(id, out ulong value) && value != 0 && id.All(char.IsAsciiDigit);
    private static void Save(string path, string id) {
        File.WriteAllText(path + ".tmp", id);
        File.Move(path + ".tmp", path, true);
    }

    internal async Task<string> Refresh(Endpoint target, Display display, CancellationToken token) {
        await gate.WaitAsync(token);
        try {
            var url = target.Url.GetLeftPart(UriPartial.Path);
            var path = Path.Combine(folder, "ASF-Notifier." + target.Url.Segments[^2].TrimEnd('/') + ".message-id");
            if (path != currentPath) {
                messageId = null;
                retryAfter = default;
                currentPath = path;
            }
            if (DateTime.UtcNow < retryAfter) return Status;
            if (messageId == null && File.Exists(path)) {
                string saved = File.ReadAllText(path).Trim();
                if (!ValidId(saved)) return Status = "Nachrichten-ID prüfen: " + Path.GetFileName(path);
                messageId = saved;
            }
            for (int attempt = 0; attempt < 2; attempt++) {
                bool create = messageId == null;
                if (create) {
                    Directory.CreateDirectory(folder);
                    // Reserve before POST. An ambiguous timeout must not create duplicates every minute.
                    Save(path, "pending");
                }
                using var request = new HttpRequestMessage(create ? HttpMethod.Post : HttpMethod.Patch,
                    create ? target.Url : new Uri(url + "/messages/" + messageId));
                request.Content = new ByteArrayContent(Payload(display,create));
                request.Content.Headers.ContentType = new("application/json");
                using var response = await http.SendAsync(request,token);
                if (response.IsSuccessStatusCode) {
                    if (create) {
                        using var data = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
                        var id = data.RootElement.GetProperty("id").GetString();
                        if (!ValidId(id)) return Status = "Discord-Antwort ohne Nachrichten-ID";
                        messageId = id;
                    }
                    if (create || !File.Exists(path) || File.ReadAllText(path).Trim() != messageId) Save(path,messageId!);
                    return Status = $"Discord OK ({DateTime.UtcNow:HH:mm:ss} UTC)";
                }
                if (!create && response.StatusCode == HttpStatusCode.NotFound) {
                    using var data = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
                    if (data.RootElement.TryGetProperty("code",out var code) && code.TryGetInt32(out int n) && n == 10008) {
                        File.Delete(path);
                        messageId = null;
                        continue;
                    }
                }
                if (create && (int)response.StatusCode is >= 400 and < 500) File.Delete(path);
                if ((int)response.StatusCode == 429) {
                    var header = response.Headers.RetryAfter;
                    retryAfter = header?.Date?.UtcDateTime ?? DateTime.UtcNow.Add(header?.Delta ?? TimeSpan.FromMinutes(1));
                }
                return Status = $"Discord HTTP {(int)response.StatusCode}";
            }
            return Status = "Nachricht nicht verfügbar";
        } catch (Exception e) when (e is not OutOfMemoryException) {
            return Status = "Discord " + e.GetType().Name;
        } finally { gate.Release(); }
    }
}
