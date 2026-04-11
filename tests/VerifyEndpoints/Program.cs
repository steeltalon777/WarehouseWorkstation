using System;
using System.Net.Http;
using System.Threading.Tasks;

var baseUrl = "http://127.0.0.1:8000/api/v1";
var rootToken = "9d5c0496-a32b-4d55-be0d-1fcfede4fd5a";
var deviceToken = "9eed7417-a854-4d9a-90ed-3d3c98714e07";

using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

Console.WriteLine("=== VERIFICATION TEST ===");
Console.WriteLine();

// 1. Bootstrap sync
await Test("POST /bootstrap/sync", async () =>
{
    using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/bootstrap/sync");
    req.Headers.TryAddWithoutValidation("X-User-Token", rootToken);
    req.Headers.TryAddWithoutValidation("X-Device-Token", deviceToken);
    var r = await client.SendAsync(req);
    var body = await r.Content.ReadAsStringAsync();
    Console.WriteLine($"  Status: {(int)r.StatusCode} {r.ReasonPhrase}");
    Console.WriteLine($"  Body: {body.Substring(0, Math.Min(800, body.Length))}");
});

// 2. Ping
await Test("POST /ping", async () =>
{
    using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/ping");
    req.Headers.TryAddWithoutValidation("X-Device-Token", deviceToken);
    req.Content = new StringContent("{\"site_id\":0,\"device_id\":0,\"last_server_seq\":0,\"outbox_count\":0,\"client_time\":\"2026-04-11T12:00:00Z\"}",
        System.Text.Encoding.UTF8, "application/json");
    var r = await client.SendAsync(req);
    var body = await r.Content.ReadAsStringAsync();
    Console.WriteLine($"  Status: {(int)r.StatusCode} {r.ReasonPhrase}");
    Console.WriteLine($"  Body: {body.Substring(0, Math.Min(300, body.Length))}");
});

// 3. Auth context (confirm root)
await Test("GET /auth/context", async () =>
{
    using var req = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/auth/context");
    req.Headers.TryAddWithoutValidation("X-User-Token", rootToken);
    var r = await client.SendAsync(req);
    var body = await r.Content.ReadAsStringAsync();
    Console.WriteLine($"  Status: {(int)r.StatusCode} {r.ReasonPhrase}");
    Console.WriteLine($"  Body: {body.Substring(0, Math.Min(300, body.Length))}");
});

// 4. Health
await Test("GET /health", async () =>
{
    var r = await client.GetAsync($"{baseUrl}/health");
    var body = await r.Content.ReadAsStringAsync();
    Console.WriteLine($"  Status: {(int)r.StatusCode}");
});

// 5. Ready
await Test("GET /ready", async () =>
{
    var r = await client.GetAsync($"{baseUrl}/ready");
    var body = await r.Content.ReadAsStringAsync();
    Console.WriteLine($"  Status: {(int)r.StatusCode}");
});

Console.WriteLine();
Console.WriteLine("=== DONE ===");

static async Task Test(string name, Func<Task> action)
{
    Console.Write($"[{name}] ");
    try { await action(); }
    catch (Exception ex) { Console.WriteLine($"ERROR: {ex.Message}"); }
    Console.WriteLine();
}
