using SteroidNativeAot;

Console.WriteLine("=== Steroid Auth — Native AOT Client (https://steroidsauth.pages.dev) ===");
Console.Write("Public Application ID (app_...): ");
var appId = Console.ReadLine()?.Trim() ?? "";

using var client = new SteroidAotClient(appId, "1.0.0", "https://steroidsauth.pages.dev");
var init = await client.InitializeAsync();
Console.WriteLine($"Init: {init?.Success} — {init?.Message}");
if (init?.Success != true) return;

Console.Write("1. Login | 2. License Only: ");
var opt = Console.ReadLine()?.Trim();
ApiEnvelope? res;
if (opt == "1")
{
    Console.Write("Username: "); var u = Console.ReadLine()?.Trim() ?? "";
    Console.Write("Password: "); var p = Console.ReadLine()?.Trim() ?? "";
    res = await client.LoginAsync(u, p);
}
else
{
    Console.Write("License Key: "); var k = Console.ReadLine()?.Trim() ?? "";
    res = await client.ActivateLicenseAsync(k);
}

Console.WriteLine($"Auth: {res?.Success} — {res?.Message}");
if (res?.Success == true)
{
    Console.WriteLine($"User: {client.CurrentUser?.Username} ({client.CurrentUser?.SubscriptionTier})");
    var sess = await client.CheckSessionAsync();
    Console.WriteLine($"Session Valid: {sess?.Success}");
    await client.LogoutAsync();
}
