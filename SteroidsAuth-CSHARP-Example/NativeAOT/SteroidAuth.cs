using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SteroidNativeAot;

public sealed record InitReq(
    [property: JsonPropertyName("applicationId")] string? ApplicationId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("ownerId")] string? OwnerId,
    [property: JsonPropertyName("secret")] string? Secret,
    [property: JsonPropertyName("version")] string Version);

public sealed record LoginReq(
    [property: JsonPropertyName("applicationId")] string? ApplicationId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("ownerId")] string? OwnerId,
    [property: JsonPropertyName("secret")] string? Secret,
    [property: JsonPropertyName("username")] string Username,
    [property: JsonPropertyName("password")] string Password,
    [property: JsonPropertyName("hwid")] string Hwid,
    [property: JsonPropertyName("installationId")] string InstallationId,
    [property: JsonPropertyName("version")] string Version);

public sealed record LicenseReq(
    [property: JsonPropertyName("applicationId")] string? ApplicationId,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("ownerId")] string? OwnerId,
    [property: JsonPropertyName("secret")] string? Secret,
    [property: JsonPropertyName("licenseKey")] string LicenseKey,
    [property: JsonPropertyName("hwid")] string Hwid,
    [property: JsonPropertyName("installationId")] string InstallationId,
    [property: JsonPropertyName("version")] string Version);

public sealed record VarReq(
    [property: JsonPropertyName("applicationId")] string? ApplicationId,
    [property: JsonPropertyName("key")] string Key);

public sealed record SessionUser(
    [property: JsonPropertyName("username")] string Username,
    [property: JsonPropertyName("subscriptionTier")] string SubscriptionTier,
    [property: JsonPropertyName("isLifetime")] bool IsLifetime);

public sealed record EnvelopeData(
    [property: JsonPropertyName("applicationId")] string? ApplicationId,
    [property: JsonPropertyName("accessToken")] string? AccessToken,
    [property: JsonPropertyName("value")] string? Value,
    [property: JsonPropertyName("user")] SessionUser? User);

public sealed record ApiEnvelope(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("errorCode")] string? ErrorCode,
    [property: JsonPropertyName("data")] EnvelopeData? Data);

[JsonSerializable(typeof(InitReq))]
[JsonSerializable(typeof(LoginReq))]
[JsonSerializable(typeof(LicenseReq))]
[JsonSerializable(typeof(VarReq))]
[JsonSerializable(typeof(ApiEnvelope))]
internal partial class AotJsonContext : JsonSerializerContext { }

public sealed class SteroidAotClient : IDisposable
{
    private readonly HttpClient _http;
    private string? _appId;
    private readonly string? _name, _ownerId, _secret;
    private readonly string _version;
    private string? _token;

    public string Hwid { get; }
    public SessionUser? CurrentUser { get; private set; }

    public SteroidAotClient(string applicationId, string version = "1.0.0", string baseUrl = "https://steroidsauth.pages.dev")
    {
        _appId = applicationId.Trim();
        _version = version;
        Hwid = "aot_" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.MachineName + ":" + _appId)))[..24].ToLowerInvariant();
        _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SteroidAuth-AOT/1.0");
    }

    public SteroidAotClient(string name, string ownerId, string secret, string version = "1.0.0", string baseUrl = "https://steroidsauth.pages.dev")
    {
        _name = name.Trim(); _ownerId = ownerId.Trim(); _secret = secret.Trim(); _version = version;
        Hwid = "aot_" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.MachineName + ":" + _name)))[..24].ToLowerInvariant();
        _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SteroidAuth-AOT/1.0");
    }

    public async Task<ApiEnvelope?> InitializeAsync()
    {
        var json = JsonSerializer.Serialize(new InitReq(_appId, _name, _ownerId, _secret, _version), AotJsonContext.Default.InitReq);
        var res = await SendAsync("api/v1/client/init", json, false);
        if (res?.Success == true && res.Data?.ApplicationId is not null) _appId = res.Data.ApplicationId;
        return res;
    }

    public async Task<ApiEnvelope?> LoginAsync(string username, string password)
    {
        var json = JsonSerializer.Serialize(new LoginReq(_appId, _name, _ownerId, _secret, username, password, Hwid, Hwid, _version), AotJsonContext.Default.LoginReq);
        var res = await SendAsync("api/v1/client/login", json, false);
        if (res?.Success == true && res.Data is not null) { _token = res.Data.AccessToken; CurrentUser = res.Data.User; }
        return res;
    }

    public async Task<ApiEnvelope?> ActivateLicenseAsync(string licenseKey)
    {
        var json = JsonSerializer.Serialize(new LicenseReq(_appId, _name, _ownerId, _secret, licenseKey, Hwid, Hwid, _version), AotJsonContext.Default.LicenseReq);
        var res = await SendAsync("api/v1/client/license/activate", json, false);
        if (res?.Success == true && res.Data is not null) { _token = res.Data.AccessToken; CurrentUser = res.Data.User; }
        return res;
    }

    public Task<ApiEnvelope?> CheckSessionAsync() => SendAsync("api/v1/client/session/check", "{}", true);
    public Task<ApiEnvelope?> LogoutAsync() => SendAsync("api/v1/client/logout", "{}", true);

    private async Task<ApiEnvelope?> SendAsync(string path, string json, bool auth)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        if (auth && !string.IsNullOrEmpty(_token)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        using var resp = await _http.SendAsync(req);
        return JsonSerializer.Deserialize(await resp.Content.ReadAsStringAsync(), AotJsonContext.Default.ApiEnvelope);
    }

    public void Dispose() => _http.Dispose();
}
