using SteroidAuth;

Console.ForegroundColor = ConsoleColor.Red;
Console.WriteLine("==============================================");
Console.WriteLine("   Steroid Auth — Official C# Console Client  ");
Console.WriteLine("   Endpoint: https://steroidsauth.pages.dev   ");
Console.WriteLine("==============================================");
Console.ResetColor();

static string EnvOrAsk(string env, string label, string fallback = "")
{
    var v = Environment.GetEnvironmentVariable(env);
    if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
    Console.Write(string.IsNullOrEmpty(fallback) ? $"{label}: " : $"{label} [{fallback}]: ");
    var input = Console.ReadLine()?.Trim();
    return string.IsNullOrEmpty(input) ? fallback : input;
}

var baseUrl = EnvOrAsk("STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev");
var appName = EnvOrAsk("STEROID_APP_NAME", "App Name (leave blank for Public App ID)");

using SteroidAuthClient auth = !string.IsNullOrWhiteSpace(appName)
    ? new SteroidAuthClient(
        name: appName,
        ownerId: EnvOrAsk("STEROID_OWNER_ID", "Owner ID (own_...)"),
        secret: EnvOrAsk("STEROID_APP_SECRET", "App Secret (sec_...)"),
        version: "1.0.0",
        baseUrl: baseUrl)
    : new SteroidAuthClient(
        applicationId: EnvOrAsk("STEROID_APP_ID", "Public Application ID (app_...)"),
        version: "1.0.0",
        baseUrl: baseUrl);

Console.WriteLine($"\nConnecting (HWID: {auth.Hwid})...");
var init = await auth.InitializeAsync();
if (!init.Success)
{
    Console.WriteLine($"[!] Init failed: {init.Message} ({init.ErrorCode})");
    return;
}

Console.WriteLine($"[+] Connected to {init.Data?.Name} v{init.Data?.Version}");
Console.WriteLine("\n[1] Login\n[2] Register\n[3] License Key Only\n[4] Upgrade Existing User");
Console.Write("Option: ");
var opt = Console.ReadLine()?.Trim();

SteroidResponse<AuthSessionData> authRes;
if (opt == "1")
{
    authRes = await auth.LoginAsync(EnvOrAsk("STEROID_USERNAME", "Username"), EnvOrAsk("STEROID_PASSWORD", "Password"));
}
else if (opt == "2")
{
    var u = EnvOrAsk("STEROID_USERNAME", "Username");
    var p = EnvOrAsk("STEROID_PASSWORD", "Password");
    var e = EnvOrAsk("STEROID_EMAIL", "Email (optional)");
    var k = EnvOrAsk("STEROID_LICENSE_KEY", "License Key (optional)");
    authRes = await auth.RegisterAsync(u, p, string.IsNullOrWhiteSpace(e) ? null : e, string.IsNullOrWhiteSpace(k) ? null : k);
}
else if (opt == "4")
{
    var upg = await auth.UpgradeLicenseAsync(EnvOrAsk("STEROID_USERNAME", "Existing Username"), EnvOrAsk("STEROID_LICENSE_KEY", "Upgrade License Key"));
    Console.WriteLine(upg.Success ? $"[+] Upgraded: {upg.Message}" : $"[!] Failed: {upg.Message}");
    return;
}
else
{
    authRes = await auth.ActivateLicenseAsync(EnvOrAsk("STEROID_LICENSE_KEY", "License Key"));
}

if (!authRes.Success)
{
    Console.WriteLine($"[!] Denied: {authRes.Message} ({authRes.ErrorCode})");
    return;
}

Console.WriteLine($"\n[+] Authenticated as {auth.CurrentUser?.Username}");
Console.WriteLine($"    Tier     : {auth.CurrentUser?.SubscriptionTier}");
Console.WriteLine($"    Lifetime : {auth.CurrentUser?.IsLifetime}");
Console.WriteLine($"    Expires  : {(auth.CurrentUser?.IsLifetime == true ? "Never" : auth.CurrentUser?.ExpiresAt?.ToString("u"))}");
Console.WriteLine($"    HWID Lock: {auth.CurrentUser?.HwidLock} ({auth.CurrentUser?.Hwid})");

var sess = await auth.CheckSessionAsync();
Console.WriteLine($"[+] Session Valid : {sess.Success}");
var sub = await auth.GetSubscriptionsAsync();
Console.WriteLine($"[+] Subscription  : {sub.Data?.TierName} (Active={sub.Data?.Active})");

Console.Write("\nFetch variable key (or Enter to skip): ");
var varKey = Console.ReadLine()?.Trim();
if (!string.IsNullOrWhiteSpace(varKey))
{
    var v = await auth.GetVariableAsync(varKey);
    Console.WriteLine(v.Success ? $"[+] {varKey} = {v.Data?.Value}" : $"[!] Variable error: {v.Message}");
}

await auth.LogoutAsync();
Console.WriteLine("[+] Logged out cleanly.");
