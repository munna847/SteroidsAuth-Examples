<div align="center">

# Steroid Auth — Official Multi-Language SDK & Examples

**Cloud Authentication, Hardware-ID Licensing, Encrypted Variables & Remote File Vault**

[![Live Platform](https://img.shields.io/badge/Platform-steroidsauth.pages.dev-FF1E38?style=for-the-badge)](https://steroidsauth.pages.dev)
[![Documentation](https://img.shields.io/badge/Docs-Read_API_Docs-13090C?style=for-the-badge)](https://steroidsauth.pages.dev/docs)

</div>

---

All SDKs and example applications in this repository connect out-of-the-box to:

```text
https://steroidsauth.pages.dev
```

Obtain your **Application Name**, **Owner ID**, and **App Secret** (or **Public App ID**) from [Dashboard → Applications](https://steroidsauth.pages.dev/dashboard/applications).

---

## Included Language Examples

| Language | Folder | Features Covered |
|---|---|---|
| **C++ (MSVC / CMake)** | [SteroidsAuth-CPP-Example](./SteroidsAuth-CPP-Example) | Visual Studio `.sln`, WinHTTP TLS, Registry `MachineGuid` HWID, Login, Register, License, Upgrade, Variables |
| **C# (.NET 10)** | [SteroidsAuth-CSHARP-Example](./SteroidsAuth-CSHARP-Example) | `Console`, `WinForms`, `WPF`, & `NativeAOT` (`PublishAot=true`) single-file SDK |
| **Python 3** | [SteroidsAuth-Python-Example](./SteroidsAuth-Python-Example) | Zero-dependency SDK + interactive CLI + HWID binding |
| **JavaScript (Node 18+)** | [SteroidsAuth-JavaScript-Example](./SteroidsAuth-JavaScript-Example) | Native `fetch` SDK + interactive menu |
| **TypeScript** | [SteroidsAuth-TypeScript-Example](./SteroidsAuth-TypeScript-Example) | Strict TypeScript definitions + interactive CLI |
| **Go** | [SteroidsAuth-Go-Example](./SteroidsAuth-Go-Example) | Idiomatic `net/http` client + context support |
| **Rust** | [SteroidsAuth-Rust-Example](./SteroidsAuth-Rust-Example) | Async `tokio` + `reqwest` + `serde_json` |
| **Java 11+** | [SteroidsAuth-Java-Example](./SteroidsAuth-Java-Example) | Native `java.net.http.HttpClient` SDK |
| **Kotlin (JVM)** | [SteroidsAuth-Kotlin-Example](./SteroidsAuth-Kotlin-Example) | Clean Kotlin JVM SDK + example |
| **PHP 8.1+** | [SteroidsAuth-PHP-Example](./SteroidsAuth-PHP-Example) | cURL client + interactive CLI |
| **VB.NET** | [SteroidsAuth-VB-Example](./SteroidsAuth-VB-Example) | Standalone .NET Visual Basic Console SDK |
| **Ruby 3** | [SteroidsAuth-Ruby-Example](./SteroidsAuth-Ruby-Example) | Zero-dependency `Net::HTTP` SDK |
| **Lua / LuaJIT** | [SteroidsAuth-Lua-Example](./SteroidsAuth-Lua-Example) | Lightweight Lua SDK + CLI menu |
| **Perl 5** | [SteroidsAuth-Perl-Example](./SteroidsAuth-Perl-Example) | Core `HTTP::Tiny` + `JSON::PP` SDK |

---

## Core Client Workflow (All Languages)

1. **`Initialize()`** → Validates your application credentials, version compatibility, and loads Public Variables.
2. **`Login()` / `Register()` / `ActivateLicense()`** → Authenticates the end-user or license key with HWID enforcement.
3. **`UpgradeLicense()`** → Lets an existing user redeem an unused license key to extend/upgrade their tier.
4. **`CheckSession()` / `GetSubscriptions()`** → Confirms active session & license revocation status on the server.
5. **`GetVariable()` / `DownloadFile()` / `Logout()`** → Fetches protected cloud values, binary downloads, and cleanly revokes sessions.

## License

MIT License — see `LICENSE` inside each example folder.
