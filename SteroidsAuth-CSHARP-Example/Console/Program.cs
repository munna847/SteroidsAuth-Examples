using System.Diagnostics;
using SteroidAuth;

namespace SteroidsAuthCSharpConsole;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        PrintHeader();

        if (Debugger.IsAttached)
        {
            WriteWarn("[!] Notice: Managed debugger attached (dev inspection mode).");
        }

        // Option A: Paste your credentials directly from https://steroidsauth.pages.dev/dashboard
        const string presetName = "";      // e.g. "MyAwesomeApp"
        const string presetOwnerId = "";   // e.g. "own_xxxxxxxx"
        const string presetSecret = "";    // e.g. "sec_xxxxxxxx"
        const string version = "1.0.0";

        var baseUrl = EnvOrAsk("STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev");
        var appName = !string.IsNullOrWhiteSpace(presetName)
            ? presetName
            : EnvOrAsk("STEROID_APP_NAME", "App Name (leave blank for Public App ID mode)");

        using SteroidAuthClient client = !string.IsNullOrWhiteSpace(appName)
            ? new SteroidAuthClient(
                name: appName,
                ownerId: !string.IsNullOrWhiteSpace(presetOwnerId) ? presetOwnerId : EnvOrAsk("STEROID_OWNER_ID", "Owner ID (own_...)"),
                secret: !string.IsNullOrWhiteSpace(presetSecret) ? presetSecret : EnvOrAsk("STEROID_APP_SECRET", "App Secret (sec_...)"),
                version: version,
                baseUrl: baseUrl)
            : new SteroidAuthClient(
                applicationId: EnvOrAsk("STEROID_APP_ID", "Public Application ID (app_...)"),
                version: version,
                baseUrl: baseUrl);

        Console.WriteLine($"\n[*] Connecting to {baseUrl} (HWID: {client.Hwid})...");
        var init = await client.InitializeAsync();
        if (!init.Success)
        {
            WriteErr($"[!] Initialization Failed: {init.Message} ({init.ErrorCode})");
            return 1;
        }

        WriteOk($"[+] Connected to {init.Data?.Name} v{init.Data?.Version} ({init.Data?.ApplicationId})");
        var ver = await client.CheckVersionAsync();
        Console.WriteLine($"[*] Version Check: {ver.Message}");

        while (true)
        {
            Console.WriteLine("\n====== AUTHENTICATION MENU ======");
            Console.WriteLine("  [1] Login (Username & Password)");
            Console.WriteLine("  [2] Register Account (+ Optional License)");
            Console.WriteLine("  [3] License Key Only");
            Console.WriteLine("  [4] Upgrade Existing User with License");
            Console.WriteLine("  [5] Validate License Key (No Consume)");
            Console.WriteLine("  [0] Exit");
            Console.Write("Select Option: ");
            var opt = Console.ReadLine()?.Trim();

            SteroidResponse<AuthSessionData> authRes;
            switch (opt)
            {
                case "1":
                    authRes = await client.LoginAsync(EnvOrAsk("STEROID_USERNAME", "Username"), EnvOrAsk("STEROID_PASSWORD", "Password"));
                    break;
                case "2":
                    var u = EnvOrAsk("STEROID_USERNAME", "Username");
                    var p = EnvOrAsk("STEROID_PASSWORD", "Password");
                    var e = EnvOrAsk("STEROID_EMAIL", "Email (optional)");
                    var k = EnvOrAsk("STEROID_LICENSE_KEY", "License Key (optional)");
                    authRes = await client.RegisterAsync(u, p, string.IsNullOrWhiteSpace(e) ? null : e, string.IsNullOrWhiteSpace(k) ? null : k);
                    break;
                case "3":
                    authRes = await client.ActivateLicenseAsync(EnvOrAsk("STEROID_LICENSE_KEY", "License Key (STRD-...)"));
                    break;
                case "4":
                    var upg = await client.UpgradeLicenseAsync(EnvOrAsk("STEROID_USERNAME", "Existing Username"), EnvOrAsk("STEROID_LICENSE_KEY", "Upgrade License Key"));
                    if (upg.Success) WriteOk($"[+] Upgraded: {upg.Message}");
                    else WriteErr($"[!] Upgrade Failed: {upg.Message}");
                    continue;
                case "5":
                    var val = await client.ValidateLicenseAsync(EnvOrAsk("STEROID_LICENSE_KEY", "License Key to Validate"));
                    Console.WriteLine($"[*] License Status: {val.Message} | Valid={val.Success}");
                    continue;
                case "0":
                case null:
                case "":
                    return 0;
                default:
                    continue;
            }

            if (!authRes.Success)
            {
                WriteErr($"[!] Access Denied: {authRes.Message} ({authRes.ErrorCode})");
                continue;
            }

            if (args.Contains("--self-test"))
            {
                await RunSelfTestAsync(client);
                await client.LogoutAsync();
                return 0;
            }

            await PostLoginDashboardAsync(client);
            return 0;
        }
    }

    private static async Task PostLoginDashboardAsync(SteroidAuthClient client)
    {
        while (true)
        {
            var u = client.CurrentUser;
            Console.WriteLine("\n================ USER DASHBOARD ================");
            Console.WriteLine($"  User      : {u?.Username} ({u?.Email ?? "no email"})");
            Console.WriteLine($"  Tier      : {u?.SubscriptionTier} (Level {u?.SubscriptionLevel})");
            Console.WriteLine($"  Expires   : {(u?.IsLifetime == true ? "Lifetime Access" : u?.ExpiresAt?.ToString("u") ?? "Active")}");
            Console.WriteLine($"  HWID Lock : {u?.HwidLock} ({u?.Hwid ?? client.Hwid})");
            Console.WriteLine("================================================");
            Console.WriteLine("  [1] Verify Active Session");
            Console.WriteLine("  [2] Check Subscription & Feature Permissions");
            Console.WriteLine("  [3] Fetch Protected Cloud Variable");
            Console.WriteLine("  [4] List Authorized Cloud Files");
            Console.WriteLine("  [5] Run Automated Integration Self-Test");
            Console.WriteLine("  [0] Logout & Exit");
            Console.Write("Choice: ");

            var ch = Console.ReadLine()?.Trim();
            if (ch == "1")
            {
                var s = await client.CheckSessionAsync();
                if (s.Success) WriteOk($"[+] Session Valid (Expires {s.Data?.ExpiresAt:u})");
                else WriteErr($"[!] Invalid: {s.Message}");
            }
            else if (ch == "2")
            {
                var sub = await client.GetSubscriptionsAsync();
                Console.WriteLine($"[+] Subscription: {sub.Data?.TierName} (Active={sub.Data?.Active}, Level={sub.Data?.Level})");
                Console.WriteLine(client.HasSubscriptionLevel(1) ? "[+] Standard Tier (Lvl >= 1): Unlocked" : "[-] Standard Tier: Locked");
                Console.WriteLine(client.HasSubscriptionLevel(2) ? "[+] VIP / Pro Tier (Lvl >= 2): Unlocked" : "[-] VIP / Pro Tier (Lvl >= 2): Locked");
            }
            else if (ch == "3")
            {
                Console.Write("Variable key: ");
                var key = Console.ReadLine()?.Trim() ?? "";
                var v = await client.GetVariableAsync(key);
                if (v.Success) WriteOk($"[+] {key} = {v.Data?.Value}");
                else WriteErr($"[!] {v.Message}");
            }
            else if (ch == "4")
            {
                var files = await client.ListFilesAsync();
                if (!files.Success || files.Data is null || files.Data.Count == 0)
                {
                    Console.WriteLine("No authorized files available.");
                }
                else
                {
                    foreach (var f in files.Data)
                    {
                        Console.WriteLine($" - {f.FileName} ({f.SizeBytes} bytes) [ID: {f.Id}]");
                    }
                }
            }
            else if (ch == "5")
            {
                await RunSelfTestAsync(client);
            }
            else if (ch == "0" || string.IsNullOrEmpty(ch))
            {
                await client.LogoutAsync();
                WriteOk("[+] Logged out cleanly.");
                break;
            }
        }
    }

    private static async Task RunSelfTestAsync(SteroidAuthClient client)
    {
        Console.WriteLine("\n[*] Running Automated C# Integration Tests...");
        var ver = await client.CheckVersionAsync();
        var sess = await client.CheckSessionAsync();
        var sub = await client.GetSubscriptionsAsync();
        var files = await client.ListFilesAsync();
        Console.WriteLine($"  - Debugger Check : {(Debugger.IsAttached ? "ATTACHED" : "CLEAN")}");
        Console.WriteLine($"  - Version Check  : {(ver.Success ? "PASS" : "FAIL")}");
        Console.WriteLine($"  - Session Check  : {(sess.Success ? "PASS" : "FAIL")}");
        Console.WriteLine($"  - Subscription   : {(sub.Success ? "PASS" : "FAIL")}");
        Console.WriteLine($"  - Cloud Files API: {(files.Success ? "PASS" : "FAIL")}");
    }

    private static void PrintHeader()
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(@"
   _____ _                 _     _   ___        _   _     
  / ____| |               (_)   | | / _ \      | | | |    
 | (___ | |_ ___ _ __ ___  _  __| |/ /_\ \_   _| |_| |__  
  \___ \| __/ _ \ '__/ _ \| |/ _` ||  _  | | | | __| '_ \ 
  ____) | ||  __/ | | (_) | | (_| || | | | |_| | |_| | | |
 |_____/ \__\___|_|  \___/|_|\__,_|\_| |_/\__,_|\__|_| |_|
        Official C# Console Client • https://steroidsauth.pages.dev
");
        Console.ResetColor();
    }

    private static string EnvOrAsk(string env, string label, string fallback = "")
    {
        var v = Environment.GetEnvironmentVariable(env);
        if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
        Console.Write(string.IsNullOrEmpty(fallback) ? $"{label}: " : $"{label} [{fallback}]: ");
        var input = Console.ReadLine()?.Trim();
        return string.IsNullOrEmpty(input) ? fallback : input;
    }

    private static void WriteOk(string m) { Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine(m); Console.ResetColor(); }
    private static void WriteWarn(string m) { Console.ForegroundColor = ConsoleColor.Yellow; Console.WriteLine(m); Console.ResetColor(); }
    private static void WriteErr(string m) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine(m); Console.ResetColor(); }
}
