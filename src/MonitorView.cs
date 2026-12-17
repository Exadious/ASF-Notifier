using System.Collections.Concurrent;
using System.Reflection;
using ArchiSteamFarm.Plugins;
using ArchiSteamFarm.Plugins.Interfaces;
using ArchiSteamFarm.Steam;
using ASF = ArchiSteamFarm.Core.ASF;

namespace Exadious.Notifier;

public sealed partial class Notifier {
    private readonly ConcurrentDictionary<string,string> indicators = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim changed = new(0,1);
    private DiscordMonitor? monitor;
    private Endpoint? Destination => settings.Enabled && settings.Monitor
        ? settings.Targets.FirstOrDefault(e => e.Name == "Discord") : null;

    private void Changed() {
        try { changed.Release(); } catch (SemaphoreFullException) { }
    }

    private Display View() {
        var bots = Bot.BotsReadOnly?.Values.OrderBy(b => b.BotName).ToArray() ?? [];
        string name = bots.Length == 1 ? bots[0].BotName : $"{bots.Length} Bots";
        string states = bots.Length == 0 ? "⚪ Keine Bots geladen" : string.Join("\n", bots.Select(bot =>
            (bot.IsConnectedAndLoggedOn ? "🟢 Online" : "🔴 Offline") + (bots.Length == 1 ? "" : " • " + bot.BotName)));
        List<string> plugins = [];
        // ASF 7 exposes no public enumeration. Read only the loaded instances, never create new ones.
        var active = typeof(PluginsCore).GetProperty("ActivePlugins", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (active?.GetValue(null) is IEnumerable<IPlugin> loaded) {
            foreach (var plugin in loaded) {
                try {
                    string key = plugin.GetType().Assembly.GetName().Name ?? plugin.Name;
                    string icon = indicators.TryGetValue(key, out var state) ? state : "⚪";
                    plugins.Add($"{plugin.Name} · {plugin.Version} {icon}");
                } catch (Exception) { plugins.Add("Unlesbares Plugin 🔴"); }
            }
        }
        if (plugins.Count == 0) plugins.Add("⚪ Pluginliste nicht verfügbar");
        return new(name, states, string.Join("\n",plugins.OrderBy(p=>p)));
    }

    private async Task<string> Refresh(CancellationToken ct) {
        var target = Destination;
        if (monitor == null || target == null) return "Monitor inaktiv";
        var status = await monitor.Refresh(target, View(),ct);
        if (!status.StartsWith("Discord OK", StringComparison.Ordinal))
            ASF.ArchiLogger.LogGenericWarning("[Notifier] Monitor: " + status);
        return status;
    }

    private async Task MonitorLoop() {
        await Task.Delay(TimeSpan.FromSeconds(8));
        while (true) {
            try {
                await Refresh(CancellationToken.None);
            } catch (Exception e) when (e is not OutOfMemoryException) {
                ASF.ArchiLogger.LogGenericWarning("[Notifier] Monitor: " + e.GetType().Name);
            }
            if (await changed.WaitAsync(TimeSpan.FromSeconds(60))) await Task.Delay(2000);
        }
    }
}
