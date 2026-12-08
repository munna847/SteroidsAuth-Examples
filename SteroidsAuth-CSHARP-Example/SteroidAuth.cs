using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SteroidAuth;

public class SteroidResponse<T>
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("message")] public string Message { get; set; } = string.Empty;
    [JsonPropertyName("errorCode")] public string? ErrorCode { get; set; }
    [JsonPropertyName("requestId")] public string RequestId { get; set; } = string.Empty;
    [JsonPropertyName("data")] public T? Data { get; set; }
}

public class InitializeData
{
    [JsonPropertyName("applicationId")] public string ApplicationId { get; set; } = string.Empty;
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("version")] public string Version { get; set; } = string.Empty;
    [JsonPropertyName("minSupportedVersion")] public string MinSupportedVersion { get; set; } = string.Empty;
    [JsonPropertyName("publicVariables")] public Dictionary<string, string> PublicVariables { get; set; } = new();
}

public class ClientUserInfo
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("username")] public string Username { get; set; } = string.Empty;
    [JsonPropertyName("email")] public string? Email { get; set; }
    [JsonPropertyName("subscriptionTier")] public string SubscriptionTier { get; set; } = "Standard";
    [JsonPropertyName("subscriptionLevel")] public int SubscriptionLevel { get; set; }
    [JsonPropertyName("isLifetime")] public bool IsLifetime { get; set; }
    [JsonPropertyName("expiresAt")] public DateTimeOffset? ExpiresAt { get; set; }
    [JsonIgnore] public DateTimeOffset? SubscriptionExpiresAt => ExpiresAt;
    [JsonPropertyName("hwidLock")] public bool HwidLock { get; set; } = true;
    [JsonPropertyName("hwid")] public string? Hwid { get; set; }
}

public class AuthSessionData
{
    [JsonPropertyName("accessToken")] public string AccessToken { get; set; } = string.Empty;
    [JsonPropertyName("refreshToken")] public string? RefreshToken { get; set; }
    [JsonPropertyName("expiresAt")] public DateTimeOffset ExpiresAt { get; set; }
    [JsonPropertyName("sessionId")] public string? SessionId { get; set; }
    [JsonPropertyName("user")] public ClientUserInfo? User { get; set; }
}

public class SessionCheckData
{
    [JsonPropertyName("valid")] public bool Valid { get; set; }
    [JsonPropertyName("expiresAt")] public DateTimeOffset ExpiresAt { get; set; }
    [JsonPropertyName("user")] public ClientUserInfo? User { get; set; }
}

public class SubscriptionInfo
{
    [JsonPropertyName("active")] public bool Active { get; set; }
    [JsonPropertyName("tierName")] public string TierName { get; set; } = string.Empty;
    [JsonPropertyName("level")] public int Level { get; set; }
    [JsonPropertyName("isLifetime")] public bool IsLifetime { get; set; }
    [JsonPropertyName("expiresAt")] public DateTimeOffset? ExpiresAt { get; set; }
    [JsonIgnore] public DateTimeOffset? SubscriptionExpiresAt => ExpiresAt;
}

public class VariableData
{
    [JsonPropertyName("key")] public string Key { get; set; } = string.Empty;
    [JsonPropertyName("value")] public string Value { get; set; } = string.Empty;
    [JsonPropertyName("visibility")] public string Visibility { get; set; } = string.Empty;
}

public class AuthorizedFileInfo
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("fileName")] public string FileName { get; set; } = string.Empty;
    [JsonPropertyName("sizeBytes")] public long SizeBytes { get; set; }
    [JsonPropertyName("contentType")] public string ContentType { get; set; } = string.Empty;
}

public sealed class SteroidAuthClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly string? _name;
    private readonly string? _ownerId;
    private readonly string? _secret;
    private readonly string _version;
    private string? _applicationId;
    private string? _accessToken;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public string Hwid { get; }
    public ClientUserInfo? CurrentUser { get; private set; }
    public IReadOnlyDictionary<string, string> PublicVariables { get; private set; } = new Dictionary<string, string>();
    public bool IsAuthenticated => !string.IsNullOrEmpty(_accessToken);
    public bool HasSubscriptionLevel(int level) => IsAuthenticated && (CurrentUser?.SubscriptionLevel ?? 0) >= level;

    public Task<SteroidResponse<object>> CheckVersionAsync(CancellationToken ct = default) =>
        PostAsync<object>("api/v1/client/version/check", new
        {
            applicationId = _applicationId, name = _name, ownerId = _ownerId, secret = _secret, version = _version
        }, ct);

    public Task<SteroidResponse<object>> ValidateLicenseAsync(string licenseKey, CancellationToken ct = default) =>
        PostAsync<object>("api/v1/client/license/validate", new
        {
            applicationId = _applicationId, name = _name, ownerId = _ownerId, secret = _secret, licenseKey, hwid = Hwid, installationId = Hwid
        }, ct);

    public SteroidAuthClient(
        string name,
        string ownerId,
        string secret,
        string version,
        string baseUrl = "https://steroidsauth.pages.dev",
        string? hwid = null)
    {
        _name = name.Trim();
        _ownerId = ownerId.Trim();
        _secret = secret.Trim();
        _version = version.Trim();
        Hwid = string.IsNullOrWhiteSpace(hwid) ? ComputeHwid($"{_ownerId}:{_name}") : hwid.Trim();
        _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(20) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SteroidAuth-CSharpSDK/1.0");
    }

    public SteroidAuthClient(
        string applicationId,
        string version = "1.0.0",
        string baseUrl = "https://steroidsauth.pages.dev",
        string? hwid = null)
    {
        _applicationId = applicationId.Trim();
        _version = version.Trim();
        Hwid = string.IsNullOrWhiteSpace(hwid) ? ComputeHwid(_applicationId) : hwid.Trim();
        _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(20) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SteroidAuth-CSharpSDK/1.0");
    }

    public async Task<SteroidResponse<InitializeData>> InitializeAsync(CancellationToken ct = default)
    {
        var res = await PostAsync<InitializeData>("api/v1/client/init", new
        {
            applicationId = _applicationId,
            name = _name,
            ownerId = _ownerId,
            secret = _secret,
            version = _version
        }, ct);
        if (res.Success && res.Data is not null)
        {
            if (!string.IsNullOrWhiteSpace(res.Data.ApplicationId)) _applicationId = res.Data.ApplicationId;
            if (res.Data.PublicVariables is not null) PublicVariables = res.Data.PublicVariables;
        }
        return res;
    }

    public async Task<SteroidResponse<AuthSessionData>> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var res = await PostAsync<AuthSessionData>("api/v1/client/login", new
        {
            applicationId = _applicationId, name = _name, ownerId = _ownerId, secret = _secret,
            username, password, hwid = Hwid, installationId = Hwid, version = _version
        }, ct);
        Apply(res);
        return res;
    }

    public async Task<SteroidResponse<AuthSessionData>> RegisterAsync(
        string username, string password, string? email = null, string? licenseKey = null, CancellationToken ct = default)
    {
        var res = await PostAsync<AuthSessionData>("api/v1/client/register", new
        {
            applicationId = _applicationId, name = _name, ownerId = _ownerId, secret = _secret,
            username, password, email, licenseKey, hwid = Hwid, installationId = Hwid, version = _version
        }, ct);
        Apply(res);
        return res;
    }

    public async Task<SteroidResponse<AuthSessionData>> ActivateLicenseAsync(string licenseKey, string? username = null, CancellationToken ct = default)
    {
        var res = await PostAsync<AuthSessionData>("api/v1/client/license/activate", new
        {
            applicationId = _applicationId, name = _name, ownerId = _ownerId, secret = _secret,
            licenseKey, username, hwid = Hwid, installationId = Hwid, version = _version
        }, ct);
        Apply(res);
        return res;
    }

    public Task<SteroidResponse<object>> UpgradeLicenseAsync(string username, string licenseKey, CancellationToken ct = default) =>
        PostAsync<object>("api/v1/client/license/upgrade", new
        {
            applicationId = _applicationId, name = _name, ownerId = _ownerId, secret = _secret,
            username, licenseKey, hwid = Hwid, installationId = Hwid
        }, ct);

    public async Task<SteroidResponse<SessionCheckData>> CheckSessionAsync(CancellationToken ct = default)
    {
        var res = await PostAsync<SessionCheckData>("api/v1/client/session/check", new { }, ct);
        if (res.Success && res.Data?.User is not null) CurrentUser = res.Data.User;
        return res;
    }

    public Task<SteroidResponse<SubscriptionInfo>> GetSubscriptionsAsync(CancellationToken ct = default) =>
        PostAsync<SubscriptionInfo>("api/v1/client/subscription/validate", new { }, ct);

    public Task<SteroidResponse<VariableData>> GetVariableAsync(string key, CancellationToken ct = default) =>
        PostAsync<VariableData>("api/v1/client/variables/get", new
        {
            applicationId = _applicationId, name = _name, ownerId = _ownerId, secret = _secret, key
        }, ct);

    public async Task<SteroidResponse<List<AuthorizedFileInfo>>> ListFilesAsync(CancellationToken ct = default)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "api/v1/client/files");
        if (!string.IsNullOrEmpty(_accessToken)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        using var resp = await _http.SendAsync(req, ct);
        return await Parse<List<AuthorizedFileInfo>>(resp, ct);
    }

    public async Task<SteroidResponse<byte[]>> DownloadFileAsync(string fileId, CancellationToken ct = default)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"api/v1/client/files/{fileId}/download");
        if (!string.IsNullOrEmpty(_accessToken)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        using var resp = await _http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode) return await Parse<byte[]>(resp, ct);
        return new SteroidResponse<byte[]> { Success = true, Message = "Downloaded", Data = await resp.Content.ReadAsByteArrayAsync(ct) };
    }

    public async Task<SteroidResponse<object>> LogoutAsync(CancellationToken ct = default)
    {
        var res = await PostAsync<object>("api/v1/client/logout", new { }, ct);
        _accessToken = null;
        CurrentUser = null;
        return res;
    }

    private void Apply(SteroidResponse<AuthSessionData> res)
    {
        if (res.Success && res.Data is not null)
        {
            _accessToken = res.Data.AccessToken;
            CurrentUser = res.Data.User;
        }
    }

    private async Task<SteroidResponse<T>> PostAsync<T>(string path, object body, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body, options: _json) };
        if (!string.IsNullOrEmpty(_accessToken)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        using var resp = await _http.SendAsync(req, ct);
        return await Parse<T>(resp, ct);
    }

    private async Task<SteroidResponse<T>> Parse<T>(HttpResponseMessage resp, CancellationToken ct)
    {
        var raw = await resp.Content.ReadAsStringAsync(ct);
        try
        {
            var parsed = JsonSerializer.Deserialize<SteroidResponse<T>>(raw, _json);
            if (parsed is not null) return parsed;
        }
        catch { }
        return new SteroidResponse<T> { Success = false, Message = $"HTTP {(int)resp.StatusCode}", ErrorCode = "HTTP_ERROR" };
    }

    private static string ComputeHwid(string scope)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var guid = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography", "MachineGuid", null)?.ToString();
                if (!string.IsNullOrWhiteSpace(guid))
                {
                    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"steroid:{guid}:{Environment.MachineName}:{scope}")))[..24].ToLowerInvariant();
                    return $"hwid_{hash}";
                }
            }
        }
        catch { }
        return $"hwid_{Guid.NewGuid():N}"[..29];
    }

    public void Dispose() => _http.Dispose();
}
