using System.Text.RegularExpressions;
using NLog;
using NLog.Targets;

namespace Exadious.Notifier;

internal sealed class FreeGames(Action<string,Event,string> notify) : Target {
    // Whitelist only known fields. Never forward a raw ASF log line.
    internal static (Event Kind, string Text)? Parse(string message) {
        int start = message.IndexOf("[FreeGames] ", StringComparison.Ordinal);
        if (start < 0) return null;
        string line = message[(start+12)..];
        var owned = Regex.Match(line, @"^Ownership verified: ([as]/\d+)\b");
        if (owned.Success) {
            var id = owned.Groups[1].Value;
            var path = id[0] == 'a' ? "app" : "sub";
            return (Event.Licenses, $"Neue Steam-Lizenz bestätigt: {id} https://store.steampowered.com/{path}/{id[2..]}/");
        }
        var offers = Regex.Match(line, @"^found (?:potentially )?([1-9]\d*) (?:fresh )?free game");
        if (offers.Success) return (Event.Offers, $"Neue kostenlose Angebote zur Prüfung: {offers.Groups[1].Value}");
        var candidate = Regex.Match(line, @"\b[as]/\d+\b");
        if (!candidate.Success) return null;
        var error = Regex.Match(line, @"\b(AccessDenied|InvalidPackage|NoMatch|InvalidParam|RateLimitExceeded|RateLimited|LimitExceeded|Fail|Timeout|RegionLocked|DoesNotOwnRequiredApp|Banned|no grants|grant data incomplete|starter not confirmed|AccountLimitExceeded|ServiceUnavailable|InsufficientPrivilege|NoConnection|NotLoggedOn|different app returned)\b");
        if (error.Success) return (Event.Errors, $"Lizenzproblem bei {candidate.Value}: {error.Value}");
        return null;
    }

    protected override void Write(LogEventInfo logEvent) {
        if (Parse(logEvent.FormattedMessage) is { } item)
            notify(logEvent.LoggerName ?? "ASF", item.Kind, item.Text);
    }
}
