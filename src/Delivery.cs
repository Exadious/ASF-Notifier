using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Exadious.Notifier;

internal sealed class Delivery(HttpClient client) {
    internal static HttpClient CreateClient() {
        var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) {
            Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 512000
        };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ASF-Notifier/1.0.0.0 (+https://github.com/Exadious/ASF-Notifier)");
        return http;
    }

    internal static HttpRequestMessage Request(Endpoint endpoint, string text) {
        var request = new HttpRequestMessage(HttpMethod.Post, endpoint.Url);
        if (endpoint.Name == "ntfy") {
            request.Content = new StringContent(text, Encoding.UTF8, "text/plain");
            if (!string.IsNullOrEmpty(endpoint.Token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", endpoint.Token);
            return request;
        }
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer)) {
            json.WriteStartObject();
            if (endpoint.Name == "Discord") {
                json.WriteString("content", text);
                json.WriteStartObject("allowed_mentions");
                json.WriteStartArray("parse");
                json.WriteEndArray();
                json.WriteEndObject();
            } else {
                json.WriteString("chat_id", endpoint.Chat);
                json.WriteString("text", text);
            }
            json.WriteEndObject();
        }
        request.Content = new ByteArrayContent(buffer.ToArray());
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return request;
    }

    internal async Task<string> Send(Endpoint endpoint, string text, CancellationToken ct) {
        try {
            for (int attempt = 0; ; attempt++) {
                using var request = Request(endpoint, text);
                using var response = await client.SendAsync(request, ct).ConfigureAwait(false);
                int status = (int)response.StatusCode;
                if (response.IsSuccessStatusCode) {
                    if (endpoint.Name == "Telegram") {
                        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                        if (!json.RootElement.GetProperty("ok").GetBoolean()) return "Telegram: abgelehnt";
                    }
                    return endpoint.Name + ": OK";
                }
                var header = response.Headers.RetryAfter;
                var wait = header?.Delta ?? (header?.Date - DateTimeOffset.UtcNow) ?? TimeSpan.FromSeconds(2);
                if (attempt > 0 || (status != 429 && status < 500) || wait.TotalSeconds > 10)
                    return $"{endpoint.Name}: HTTP {status}";
                await Task.Delay(wait < TimeSpan.Zero ? TimeSpan.Zero : wait, ct).ConfigureAwait(false);
            }
        } catch (Exception e) when (e is not OutOfMemoryException) {
            return endpoint.Name + ": " + (e is OperationCanceledException ? "Timeout" : e.GetType().Name);
        }
    }
}
