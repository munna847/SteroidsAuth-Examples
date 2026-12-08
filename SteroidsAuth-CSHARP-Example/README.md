# Steroid Auth — Official C# Examples (`SteroidsAuth-CSHARP-Example`)

Official .NET examples for **https://steroidsauth.pages.dev** featuring zero third-party dependencies (`System.Net.Http.Json` + `System.Text.Json`).

## Included Projects (`SteroidsAuth.sln`)
1. **`Console/`** — Interactive CLI menu (`Login`, `Register`, `License Key Only`, `Upgrade License`, `Session Check`, `Variables`, `Files`, `Logout`)
2. **`WinForms/`** — Dark-crimson styled Windows Forms desktop app (`Login`, `Register`, `License`, live user dashboard)
3. **`WPF/`** — Sleek WPF animated client window preconfigured for `https://steroidsauth.pages.dev`
4. **`NativeAOT/`** — Single-file AOT-compatible (`PublishAot=true`) source-generated JSON client

## Quick Setup
```csharp
using SteroidAuth;

using var auth = new SteroidAuthClient(
    name: "YourAppName",
    ownerId: "own_your_owner_id",
    secret: "sec_your_app_secret",
    version: "1.0.0",
    baseUrl: "https://steroidsauth.pages.dev"
);

var init = await auth.InitializeAsync();
if (init.Success)
{
    var res = await auth.ActivateLicenseAsync("STRD-XXXX-XXXX-XXXX");
    Console.WriteLine(res.Success ? $"Authenticated: {auth.CurrentUser?.Username}" : res.Message);
}
```

## Build & Run
```bash
dotnet build SteroidsAuth.sln
dotnet run --project Console/Console.csproj
```
