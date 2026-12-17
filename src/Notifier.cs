using System.Collections.Concurrent;
using System.Text.Json;
using ArchiSteamFarm.Plugins.Interfaces;
using ArchiSteamFarm.Steam;
using ArchiSteamFarm.Steam.Data;
using ArchiSteamFarm.Steam.Integration.Callbacks;
using NLog;
using SteamKit2;
using ASF = ArchiSteamFarm.Core.ASF;

namespace Exadious.Notifier;

public sealed partial class Notifier : IBotConnection, IBotCardsFarmerInfo, IBotUserNotifications, IBotCommand, IGitHubPluginUpdates {
    public string Name => "ASF-Notifier";
    public Version Version => typeof(Notifier).Assembly.GetName().Version!;
    public string RepositoryName => "Exadious/ASF-Notifier";
    public bool CanUpdate => true;
    private readonly HttpClient http = Delivery.CreateClient();
    private volatile Settings settings = Settings.Empty;
    private readonly ConcurrentQueue<(Settings Config,string Text)> queue = new();
    private readonly SemaphoreSlim pending = new(0);
    private readonly ConcurrentDictionary<string,bool> connected = new();
    private readonly ConcurrentDictionary<string,DateTime> sent = new();
    private readonly ConcurrentDictionary<Bot,CardState> cards = new();
    private readonly SemaphoreSlim updating = new(1,1);
    private volatile string last = "Noch keine Zustellung";
    private int dropped;

    private bool Load() {
        try {
            settings = Settings.Read();
            sent.Clear();
            return true;
        } catch (Exception e) when (e is not OutOfMemoryException) {
            ASF.ArchiLogger.LogGenericWarning("[Notifier] Konfiguration ungültig. Bitte Datei und Umgebungsvariablen prüfen.");
            return false;
        }
    }

    public Task OnLoaded(CancellationToken cancellationToken = default) {
        Load();
        var config = LogManager.Configuration ?? new NLog.Config.LoggingConfiguration();
        var sink = new FreeGames(Notify) { Name = "ASFNotifierFreeGames" };
        config.AddRule(NLog.LogLevel.Info, NLog.LogLevel.Fatal, sink, "*");
        LogManager.Configuration = config;
        monitor = new DiscordMonitor(http,"config");
        _ = Task.Run(MonitorLoop);
        _ = Task.Run(Worker);
        _ = Task.Run(UpdateLoop);
        ASF.ArchiLogger.LogGenericInfo("[Notifier] " + Status());
        return Task.CompletedTask;
    }

    private string Status() => $"v{Version} | {(settings.Enabled && settings.Targets.Length > 0 ? "aktiv" : "inaktiv")} | Ziele: " +
        (settings.Targets.Length == 0 ? "keine" : string.Join(", ", settings.Targets.Select(t => t.Name))) +
        $" | Warteschlange: {queue.Count}, verworfen: {dropped} | {last} | Monitor: {(Destination == null ? "aus" : monitor?.Status)}";

    private void Notify(string bot, Event kind, string message) {
        var config = settings;
        if (!config.Accept(kind)) return;
        var text = $"[ASF • {bot}] {message}";
        if (kind is Event.Offers or Event.Errors or Event.Updates or Event.Licenses) {
            var now = DateTime.UtcNow;
            var ttl = kind == Event.Updates ? TimeSpan.FromDays(1) : TimeSpan.FromMinutes(5);
            if (sent.TryGetValue(text,out var when) && now - when < ttl) return;
            if (sent.Count >= 4096) sent.Clear();
            sent[text] = now;
        }
        if (queue.Count >= 256) { Interlocked.Increment(ref dropped); return; }
        queue.Enqueue((config, text));
        pending.Release();
    }

    private async Task<string> Deliver(Settings config, string text, CancellationToken ct) {
        var transport = new Delivery(http);
        var results = await Task.WhenAll(config.Targets.Select(t => transport.Send(t, text, ct)));
        last = string.Join(" | ", results);
        if (results.Any(r => !r.EndsWith(": OK", StringComparison.Ordinal)))
            ASF.ArchiLogger.LogGenericWarning("[Notifier] " + last);
        return last;
    }

    private async Task Worker() {
        while (true) {
            await pending.WaitAsync();
            if (!queue.TryDequeue(out var item) || !ReferenceEquals(item.Config, settings)) continue;
            await Deliver(item.Config, item.Text, CancellationToken.None);
            await Task.Delay(1100);
        }
    }

    public Task OnBotLoggedOn(Bot bot, CancellationToken cancellationToken = default) {
        if (!connected.TryGetValue(bot.BotName, out bool up) || !up) {
            connected[bot.BotName] = true;
            Changed();
            Notify(bot.BotName, Event.Connection, "Bot online");
        }
        Scan(bot);
        return Task.CompletedTask;
    }
    public Task OnBotDisconnected(Bot bot, EResult reason, CancellationToken cancellationToken = default) {
        if (connected.TryRemove(bot.BotName, out _)) Notify(bot.BotName, Event.Connection, $"Bot offline ({reason})");
        Changed();
        cards.TryRemove(bot, out _);
        return Task.CompletedTask;
    }
    public Task OnBotFarmingStarted(Bot bot, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task OnBotFarmingStopped(Bot bot, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task OnBotFarmingFinished(Bot bot, bool farmedSomething, CancellationToken cancellationToken = default) {
        if (farmedSomething) Notify(bot.BotName, Event.Farming, "Kartenfarming abgeschlossen");
        Scan(bot);
        return Task.CompletedTask;
    }

    private sealed class CardState {
        internal readonly SemaphoreSlim Gate = new(1,1);
        internal Dictionary<ulong,uint>? Previous;
        internal int Queued;
    }
    internal static long Added(Dictionary<ulong,uint> before, Dictionary<ulong,uint> after) =>
        after.Sum(kv => Math.Max(0L, (long)kv.Value - before.GetValueOrDefault(kv.Key)));

    public Task OnBotUserNotifications(Bot bot, IReadOnlyCollection<EUserNotification> notifications, CancellationToken cancellationToken = default) {
        if (notifications.Contains(EUserNotification.Items)) Scan(bot);
        return Task.CompletedTask;
    }
    private void Scan(Bot bot) {
        if (!settings.Accept(Event.Cards)) return;
        var state = cards.GetOrAdd(bot, _ => new());
        if (Interlocked.Exchange(ref state.Queued, 1) != 0) return;
        _ = Task.Run(async () => {
            await state.Gate.WaitAsync();
            try {
                if (state.Previous != null) await Task.Delay(5000);
                Interlocked.Exchange(ref state.Queued, 0);
                if (!bot.IsConnectedAndLoggedOn) return;
                using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
                var (items, _) = await bot.Actions.GetInventory(filterFunction: a => a.Type is EAssetType.TradingCard or EAssetType.FoilTradingCard, cancellationToken: timeout.Token);
                if (items == null || !cards.TryGetValue(bot,out var current) || current != state) return;
                var snapshot = items.ToDictionary(i => i.AssetID, i => i.Amount);
                long count = state.Previous == null ? 0 : Added(state.Previous, snapshot);
                if (count > 0)
                    Notify(bot.BotName, Event.Cards, $"Neue Steam-Sammelkarten: {count}");
                state.Previous = snapshot;
            } catch (Exception e) when (e is not OutOfMemoryException) {
                ASF.ArchiLogger.LogGenericWarning("[Notifier] Inventarprüfung fehlgeschlagen: " + e.GetType().Name);
            } finally { state.Gate.Release(); }
        });
    }

    private async Task UpdateLoop() {
        while (true) {
            await Task.Delay(TimeSpan.FromMinutes(2));
            if (settings.Accept(Event.Updates) || Destination != null) await Updates(CancellationToken.None);
            await Task.Delay(TimeSpan.FromHours(12));
        }
    }
    internal static readonly Dictionary<string,string> Repos = new(StringComparer.OrdinalIgnoreCase) {
        ["ASF-Notifier"] = "ASF-Notifier", ["ASFFreeGames"] = "ASFFreeGames",
        ["ArchiSteamFarm.CustomPlugins.BotScheduler"] = "ASF-Scheduler"
    };
    private async Task<string> Updates(CancellationToken ct) {
        if (!await updating.WaitAsync(0, ct)) return "Prüfung läuft bereits.";
        try {
            List<string> report = [];
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) {
                var info = asm.GetName();
                if (info.Name == null || !Repos.TryGetValue(info.Name, out var repo)) continue;
                try {
                    string json = await http.GetStringAsync($"https://api.github.com/repos/Exadious/{repo}/releases/latest", ct);
                    using var doc = JsonDocument.Parse(json);
                    if (!System.Version.TryParse(doc.RootElement.GetProperty("tag_name").GetString()?.TrimStart('v','V'), out var latest))
                        throw new FormatException();
                    var line = $"{repo}: {info.Version} → {latest}";
                    report.Add(line);
                    indicators[info.Name] = latest > info.Version ? "🟡" : "🟢";
                    if (latest > info.Version) Notify("ASF", Event.Updates, $"Update verfügbar: {line} https://github.com/Exadious/{repo}/releases/latest");
                } catch (Exception e) when (e is not OutOfMemoryException) { indicators[info.Name] = "🔴"; report.Add($"{repo}: Prüfung fehlgeschlagen"); }
            }
            Changed();
            return string.Join(" | ", report);
        } finally { updating.Release(); }
    }

    public async Task<string?> OnBotCommand(Bot? bot, EBotUserAccess access, string message, string[] args, ulong steamID = 0, CancellationToken cancellationToken = default) {
        if (args.Length == 0 || !args[0].Equals("notifier", StringComparison.OrdinalIgnoreCase) || access < EBotUserAccess.Master) return null;
        switch (args.Length == 1 ? "STATUS" : args[1].ToUpperInvariant()) {
            case "STATUS": return Status();
            case "PREVIEW":
                var view = View();
                return $"{view.Name} | {view.Bots}\n{view.Plugins}";
            case "REFRESH":
                if (access < EBotUserAccess.Owner) return "Nur für ASF-Owner.";
                return await Refresh(cancellationToken);
            case "RELOAD":
                if (access < EBotUserAccess.Owner) return "Nur für ASF-Owner.";
                if (!Load()) return "Konfiguration ungültig. Bisherige Einstellungen bleiben aktiv.";
                Changed();
                if (!settings.Accept(Event.Cards)) cards.Clear();
                foreach (var active in Bot.BotsReadOnly?.Values ?? Enumerable.Empty<Bot>()) if (active.IsConnectedAndLoggedOn) Scan(active);
                return Status();
            case "UPDATES": return await Updates(cancellationToken);
            case "TEST":
                if (access < EBotUserAccess.Owner) return "Nur für ASF-Owner.";
                var config = settings;
                return config.Accept(Event.Test) ? await Deliver(config, "[ASF-Notifier] Testnachricht – Zustellung aktiv.", cancellationToken) : "Kein aktives Ziel konfiguriert.";
            default: return "notifier status | test | reload | updates | preview | refresh";
        }
    }
}
