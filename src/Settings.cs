using System.Text.Json;
using System.Text.RegularExpressions;

namespace Exadious.Notifier;

internal enum Event { Connection, Farming, Cards, Offers, Licenses, Errors, Updates, Test }
internal record Endpoint(string Name, Uri Url, string? Chat = null, string? Token = null);

internal record Settings(Endpoint[] Targets, HashSet<Event> Events, bool Enabled, bool Monitor = true) {
    internal static readonly Settings Empty = new([], [], false);
    internal static Settings Read() {
        const string file = "config/ASF-Notifier.json.config";
        return Parse(File.Exists(file) ? File.ReadAllText(file) : "{}", Environment.GetEnvironmentVariable);
    }

    internal static Settings Parse(string json, Func<string,string?> env) {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        string Read(string name, string key) => (env("ASF_NOTIFIER_" + key) ??
            (root.TryGetProperty(name, out var item) ? item.GetString() : null) ?? "").Trim();
        var targets = new List<Endpoint>();
        var discord = Read("DiscordWebhook","DISCORD_WEBHOOK");
        if (discord.Length > 0) {
            if (!Regex.IsMatch(discord, @"^https://discord\.com/api/(?:v\d+/)?webhooks/[0-9]+/[A-Za-z0-9._-]+$")) throw new FormatException();
            targets.Add(new("Discord", new(discord + "?wait=true")));
        }
        var token = Read("TelegramToken","TELEGRAM_TOKEN");
        var chat = Read("TelegramChatId","TELEGRAM_CHAT_ID");
        if (token.Length + chat.Length > 0) {
            if (!Regex.IsMatch(token, @"^\d+:[\w-]+$") || !Regex.IsMatch(chat, @"^(?:-?\d+|@[\w]+)$")) throw new FormatException();
            targets.Add(new("Telegram", new($"https://api.telegram.org/bot{token}/sendMessage"), chat));
        }
        var ntfy = Read("NtfyUrl","NTFY_URL");
        if (ntfy.Length > 0) {
            var uri = new Uri(ntfy, UriKind.Absolute);
            if (uri.Scheme != "https" || uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0
                || !Regex.IsMatch(uri.AbsolutePath, @"^/[\w-]+$")) throw new FormatException();
            targets.Add(new("ntfy", uri, Token: Read("NtfyToken","NTFY_TOKEN")));
        }
        var events = Enum.GetValues<Event>().ToHashSet();
        if (root.TryGetProperty("Events", out var selected)) {
            events.Clear();
            foreach (var e in selected.EnumerateArray()) {
                if (!Enum.TryParse<Event>(e.GetString(), true, out var kind) || !Enum.IsDefined(kind)) throw new FormatException();
                events.Add(kind);
            }
        }
        return new(targets.ToArray(), events, !root.TryGetProperty("Enabled", out var enabled) || enabled.GetBoolean(),
            !root.TryGetProperty("DiscordMonitor", out var monitor) || monitor.GetBoolean());
    }
    internal bool Accept(Event kind) => Enabled && Targets.Length > 0 && (kind == Event.Test || Events.Contains(kind));
}
