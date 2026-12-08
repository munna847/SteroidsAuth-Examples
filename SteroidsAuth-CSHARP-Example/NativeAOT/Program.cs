using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SteroidNativeAot;

public sealed record InitRequest(
    [property: JsonPropertyName("applicationId")] string ApplicationId,
    [property: JsonPropertyName("version")] string Version);

public sealed record ActivateRequest(
    [property: JsonPropertyName("applicationId")] string ApplicationId,
    [property: JsonPropertyName("licenseKey")] string LicenseKey,
    [property: JsonPropertyName("hwid")] string Hwid,
    [property: JsonPropertyName("installationId")] string InstallationId,
    [property: JsonPropertyName("version")] string Version);

public sealed record ApiEnvelope(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("errorCode")] string? ErrorCode);

[JsonSerializable(typeof(InitRequest))]
[JsonSerializable(typeof(ActivateRequest))]
[JsonSerializable(typeof(ApiEnvelope))]
internal partial class AotJsonContext : JsonSerializerContext { }

internal static class Program
{
    static async Task Main()
    {
        Console.WriteLine("=== Steroid Auth — Native AOT Zero-Reflection Example ===");
        Console.Write("Public Application ID (app_...): ");
        var appId = Console.ReadLine()?.Trim() ?? "";
        Console.Write("License Key (STRD-...): ");
        var licenseKey = Console.ReadLine()?.Trim() ?? "";

        using var http = new HttpClient { BaseAddress = new Uri("https://steroidsauth.pages.dev/") };
        var initJson = JsonSerializer.Serialize(new InitRequest(appId, "1.0.0"), AotJsonContext.Default.InitRequest);
        using var initResp = await http.PostAsync("api/v1/client/init", new StringContent(initJson, Encoding.UTF8, "application/json"));
        var initParsed = JsonSerializer.Deserialize(await initResp.Content.ReadAsStringAsync(), AotJsonContext.Default.ApiEnvelope);
        Console.WriteLine($"Init: {initParsed?.Success} — {initParsed?.Message}");
        if (initParsed?.Success != true) return;

        var hwid = $"aot_{Environment.MachineName}";
        var actJson = JsonSerializer.Serialize(new ActivateRequest(appId, licenseKey, hwid, hwid, "1.0.0"), AotJsonContext.Default.ActivateRequest);
        using var actResp = await http.PostAsync("api/v1/client/license/activate", new StringContent(actJson, Encoding.UTF8, "application/json"));
        var actParsed = JsonSerializer.Deserialize(await actResp.Content.ReadAsStringAsync(), AotJsonContext.Default.ApiEnvelope);
        Console.WriteLine($"Activate: {actParsed?.Success} — {actParsed?.Message}");
    }
}
