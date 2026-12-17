using System.Net;
using System.Text.Json;
using Exadious.Notifier;
using NLog;

int count = 0;
void Check(bool valid, string name) {
    if (!valid) throw new Exception(name);
    Console.WriteLine($"PASS {++count}: {name}");
}
var disabled = Settings.Parse("{}", _ => null);
Check(!disabled.Accept(Event.Test), "silent with no credentials");
var settings = Settings.Parse("""
{"DiscordWebhook":"https://discord.com/api/webhooks/123/fake","TelegramToken":"123:fake","TelegramChatId":"-123","NtfyUrl":"https://example.invalid/private","NtfyToken":"dummy","Events":["Cards"]}
""", _ => null);
Check(settings.Accept(Event.Cards) && !settings.Accept(Event.Connection) && settings.Accept(Event.Test), "event selection");
Check(settings.Targets.Length == 3, "three destinations");
Check(!Settings.Parse("""{"Enabled":false,"NtfyUrl":"https://example.invalid/a"}""", _=>null).Accept(Event.Test), "master switch");
Check(Settings.Parse("{}", key=>key=="ASF_NOTIFIER_NTFY_URL" ? "https://example.invalid/test" : null).Accept(Event.Farming), "environment");
foreach (string bad in new[] { """{"DiscordWebhook":"https://example.invalid/api/webhooks/123/abc"}""",
    """{"TelegramToken":"123:fake"}""", """{"NtfyUrl":"http://example.invalid/test"}""", """{"Events":["typo"]}""" }) {
    try { Settings.Parse(bad,_=>null); throw new Exception("accepted invalid configuration"); }
    catch (FormatException) { Check(true,"reject invalid configuration"); }
}
const string message = "Karte 💚 @everyone\n\"Test\"";
foreach (var target in settings.Targets) {
    using var req = Delivery.Request(target, message);
    var body = await req.Content!.ReadAsStringAsync();
    Check(req.Method == HttpMethod.Post && !body.Contains("dummy") && !body.Contains("fake"), target.Name + " payload privacy");
    if (target.Name == "ntfy") Check(body==message && req.Headers.Authorization?.Parameter=="dummy", "ntfy bearer");
    else {
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (target.Name=="Discord") Check(root.GetProperty("content").GetString()==message && root.GetProperty("allowed_mentions").GetProperty("parse").GetArrayLength()==0,"Discord no pings");
        else Check(root.GetProperty("text").GetString()==message && root.GetProperty("chat_id").GetString()=="-123","Telegram");
    }
}
foreach (var target in settings.Targets) {
    using var http = new HttpClient(new Stub(_ => new(HttpStatusCode.OK) { Content = new StringContent("""{"ok":true}""") }));
    Check(await new Delivery(http).Send(target,message,default)==target.Name+": OK",target.Name+" simulated delivery");
}
int attempts = 0;
using (var http = new HttpClient(new Stub(_ => {
    var r = new HttpResponseMessage(++attempts==1 ? HttpStatusCode.TooManyRequests : HttpStatusCode.OK);
    r.Headers.RetryAfter = new(TimeSpan.Zero);
    return r;
}))) Check(await new Delivery(http).Send(settings.Targets[0],message,default)=="Discord: OK" && attempts==2,"rate limit retry");
using (var http = new HttpClient(new Stub(r => throw new HttpRequestException("secret "+r.RequestUri))))
    Check(await new Delivery(http).Send(settings.Targets[1],message,default)=="Telegram: HttpRequestException","redact errors");
Check(Notifier.Added(new(){{1,3},{2,2}},new(){{1,4},{3,2}})==3,"new cards and changed stacks");
Check(Notifier.Added(new(){{1,3}},new())==0,"removed cards");
Check(FreeGames.Parse("[FreeGames] found potentially 3 free games on redlib")?.Kind==Event.Offers,"initial offers");
Check(FreeGames.Parse("[FreeGames] found 2 fresh free game(s) on steamstore")?.Kind==Event.Offers,"new offers");
Check(FreeGames.Parse("[FreeGames] found 0 new game out of 14 free games on redlib")==null,"ignore zero");
Check(FreeGames.Parse("[FreeGames] a/12: OK, granted apps [none], packages [none], no grants")?.Kind==Event.Errors,"empty grants");
Check(FreeGames.Parse("[FreeGames] a/12: OK")==null,"OK alone not verified");
Check(FreeGames.Parse("[FreeGames] s/12: AccessDenied/InvalidPackage")?.Kind==Event.Errors,"package error");
Check(FreeGames.Parse("something else: secret")==null,"unrelated logs");
List<string> received=[];
var cfg = new NLog.Config.LoggingConfiguration();
cfg.AddRule(LogLevel.Info, LogLevel.Fatal, new FreeGames((bot,kind,text)=>received.Add(text)){Name="test"}, "*");
LogManager.Configuration=cfg;
LogManager.GetLogger("Check").Info("CollectGames() [FreeGames] Ownership verified: a/123 secret");
Check(received.Count==1 && received[0].Contains("/app/123/") && !received[0].Contains("secret"),"NLog verified license, no raw forwarding");
LogManager.Shutdown();
using (var http = new HttpClient(new Stub(_ => new(HttpStatusCode.OK) { Content = new StringContent("""{"ok":false}""") })))
    Check(await new Delivery(http).Send(settings.Targets[1],message,default)=="Telegram: abgelehnt","Telegram application failure");
using (var http = new HttpClient(new Stub(_ => new(HttpStatusCode.Forbidden))))
    Check(await new Delivery(http).Send(settings.Targets[0],message,default)=="Discord: HTTP 403","HTTP rejection");
var plugin = new Notifier();
Check(await plugin.OnBotCommand(null, ArchiSteamFarm.Steam.EBotUserAccess.None, "notifier", ["notifier"])==null, "reject unprivileged user");
Check(await plugin.OnBotCommand(null, ArchiSteamFarm.Steam.EBotUserAccess.Master, "notifier test", ["notifier","test"])=="Nur für ASF-Owner.", "test requires owner");
Check(FreeGames.Parse("[FreeGames] Ownership verified: s/42")?.Text.Contains("/sub/42/")==true, "verified package link");
Console.WriteLine($"{count} checks passed");
sealed class Stub(Func<HttpRequestMessage,HttpResponseMessage> handler) : HttpMessageHandler {
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token) => Task.FromResult(handler(request));
}
