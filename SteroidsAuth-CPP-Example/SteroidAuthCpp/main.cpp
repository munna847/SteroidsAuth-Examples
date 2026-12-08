#ifndef _CRT_SECURE_NO_WARNINGS
#define _CRT_SECURE_NO_WARNINGS
#endif
#include "SteroidAuth.hpp"
#include "SecurityCheck.hpp"
#include <iostream>
#include <cstdlib>
#include <memory>
#include <string>

static std::string EnvOrPrompt(const char* envName, const std::string& label, const std::string& fallback = "") {
    const char* v = std::getenv(envName);
    if (v && v[0] != '\0') return std::string(v);
    std::cout << label;
    if (!fallback.empty()) std::cout << " [" << fallback << "]";
    std::cout << ": ";
    std::string input;
    std::getline(std::cin, input);
    return input.empty() ? fallback : input;
}

static void PrintBanner() {
    std::cout << R"(
   _____ _                 _     _   ___        _   _     
  / ____| |               (_)   | | / _ \      | | | |    
 | (___ | |_ ___ _ __ ___  _  __| |/ /_\ \_   _| |_| |__  
  \___ \| __/ _ \ '__/ _ \| |/ _` ||  _  | | | | __| '_ \ 
  ____) | ||  __/ | | (_) | | (_| || | | | |_| | |_| | | |
 |_____/ \__\___|_|  \___/|_|\__,_|\_| |_/\__,_|\__|_| |_|
        Official C++ Client • https://steroidsauth.pages.dev
)" << "\n";
}

static void RunFeatureGateDemo(const steroid::SteroidAuthClient& auth) {
    std::cout << "\n====== FEATURE & TIER PERMISSIONS ======\n";
    if (auth.HasSubscriptionLevel(1)) {
        std::cout << "[+] [Standard Tier (Lvl >= 1)] Unlocked!\n";
    } else {
        std::cout << "[-] [Standard Tier] Locked.\n";
    }
    if (auth.HasSubscriptionLevel(2)) {
        std::cout << "[+] [VIP / Pro Feature (Lvl >= 2)] Unlocked!\n";
    } else {
        std::cout << "[-] [VIP / Pro Feature (Lvl >= 2)] Locked (Upgrade tier to >= 2).\n";
    }
}

static void PostLoginDashboard(steroid::SteroidAuthClient& auth) {
    while (true) {
        const auto& u = auth.CurrentUser();
        std::cout << "\n================ USER DASHBOARD ================\n"
                  << "  User      : " << u.username << " (" << (u.email.empty() ? "no email" : u.email) << ")\n"
                  << "  Tier      : " << u.subscriptionTier << " (Level " << u.subscriptionLevel << ")\n"
                  << "  Expires   : " << (u.isLifetime ? "Lifetime Access" : (u.expiresAt.empty() ? "Active" : u.expiresAt)) << "\n"
                  << "  HWID Lock : " << (u.hwidLock ? "Enabled" : "Disabled") << " (" << auth.Hwid() << ")\n"
                  << "================================================\n"
                  << "  [1] Verify Active Session\n"
                  << "  [2] Validate Subscription Status\n"
                  << "  [3] Check VIP/Tier Feature Permissions\n"
                  << "  [4] Fetch Protected Cloud Variable\n"
                  << "  [5] List Authorized Cloud Files\n"
                  << "  [6] Run Full Integration Self-Test\n"
                  << "  [0] Logout & Exit\n"
                  << "Choice: ";

        std::string act;
        std::getline(std::cin, act);

        if (act == "1") {
            auto s = auth.CheckSession();
            std::cout << (s.success ? "[+] Session VALID: " : "[!] Session INVALID: ") << s.message << "\n";
        } else if (act == "2") {
            auto sub = auth.GetSubscriptions();
            std::cout << "[+] Subscription: " << sub.message << "\n" << sub.rawJson << "\n";
        } else if (act == "3") {
            RunFeatureGateDemo(auth);
        } else if (act == "4") {
            std::string key;
            std::cout << "Variable key name: ";
            std::getline(std::cin, key);
            std::string val = auth.GetVariable(key);
            std::cout << (val.empty() ? "[!] Variable not found or empty." : "[+] Value: " + val) << "\n";
        } else if (act == "5") {
            auto files = auth.ListFiles();
            std::cout << "[+] Files Response: " << files.rawJson << "\n";
        } else if (act == "6") {
            std::cout << "\n[*] Running automated verification suite...\n";
            std::cout << "  - Debugger Check : " << (steroid::security::IsRemoteOrLocalDebuggerPresent() ? "DETECTED" : "CLEAN") << "\n";
            std::cout << "  - Version Check  : " << (auth.CheckVersion().success ? "PASS" : "FAIL") << "\n";
            std::cout << "  - Session Check  : " << (auth.CheckSession().success ? "PASS" : "FAIL") << "\n";
            std::cout << "  - Subscription   : " << (auth.GetSubscriptions().success ? "PASS" : "FAIL") << "\n";
            std::cout << "  - Cloud Files API: " << (auth.ListFiles().success ? "PASS" : "FAIL") << "\n";
        } else if (act == "0" || act.empty()) {
            auth.Logout();
            std::cout << "[+] Session revoked cleanly. Goodbye.\n";
            break;
        }
    }
}

int main(int argc, char* argv[]) {
    steroid::security::SetConsoleTitleSafe("Steroid Auth C++ Client");
    PrintBanner();

    if (steroid::security::IsRemoteOrLocalDebuggerPresent()) {
        std::cout << "[!] Notice: Debugger attached (running in dev inspection mode).\n";
    }

    // Paste your app credentials directly below OR configure STEROID_* environment variables
    const std::string presetName = "";      // e.g. "MyAwesomeApp"
    const std::string presetOwnerId = "";   // e.g. "own_xxxxxxxx"
    const std::string presetSecret = "";    // e.g. "sec_xxxxxxxx"
    const std::string presetVersion = "1.0.0";

    std::string baseUrl = EnvOrPrompt("STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev");
    std::string appName = !presetName.empty() ? presetName : EnvOrPrompt("STEROID_APP_NAME", "App Name (leave blank for Public App ID)");

    std::unique_ptr<steroid::SteroidAuthClient> auth;
    if (!appName.empty()) {
        std::string ownerId = !presetOwnerId.empty() ? presetOwnerId : EnvOrPrompt("STEROID_OWNER_ID", "Owner ID (own_...)");
        std::string secret = !presetSecret.empty() ? presetSecret : EnvOrPrompt("STEROID_APP_SECRET", "App Secret (sec_...)");
        auth = std::make_unique<steroid::SteroidAuthClient>(appName, ownerId, secret, presetVersion, baseUrl);
    } else {
        std::string appId = EnvOrPrompt("STEROID_APP_ID", "Public Application ID (app_...)");
        auth = std::make_unique<steroid::SteroidAuthClient>(appId, presetVersion, baseUrl);
    }

    std::cout << "\n[*] Connecting to " << baseUrl << " (HWID: " << auth->Hwid() << ")...\n";
    auto init = auth->Initialize();
    if (!init.success) {
        std::cerr << "[!] Init failed: " << init.message << " (" << init.errorCode << ")\n";
        return 1;
    }
    std::cout << "[+] Application Initialized (" << auth->ApplicationId() << ")\n";
    auto ver = auth->CheckVersion();
    std::cout << "[+] Version Status: " << ver.message << "\n";

    while (true) {
        std::cout << "\n====== AUTHENTICATION MENU ======\n"
                  << "  [1] Login (Username & Password)\n"
                  << "  [2] Register Account (+ Optional License)\n"
                  << "  [3] License Key Activation\n"
                  << "  [4] Upgrade Existing User Subscription\n"
                  << "  [5] Validate License Key (No Consume)\n"
                  << "  [0] Exit\n"
                  << "Option: ";

        std::string opt;
        std::getline(std::cin, opt);

        steroid::SteroidResult res;
        if (opt == "1") {
            std::string u = EnvOrPrompt("STEROID_USERNAME", "Username");
            std::string p = EnvOrPrompt("STEROID_PASSWORD", "Password");
            res = auth->Login(u, p);
        } else if (opt == "2") {
            std::string u = EnvOrPrompt("STEROID_USERNAME", "Username");
            std::string p = EnvOrPrompt("STEROID_PASSWORD", "Password");
            std::string e = EnvOrPrompt("STEROID_EMAIL", "Email (optional)");
            std::string k = EnvOrPrompt("STEROID_LICENSE_KEY", "License Key (optional)");
            res = auth->Register(u, p, e, k);
        } else if (opt == "3") {
            std::string k = EnvOrPrompt("STEROID_LICENSE_KEY", "License Key (STRD-...)");
            res = auth->ActivateLicense(k);
        } else if (opt == "4") {
            std::string u = EnvOrPrompt("STEROID_USERNAME", "Existing Username");
            std::string k = EnvOrPrompt("STEROID_LICENSE_KEY", "Upgrade License Key");
            auto upg = auth->UpgradeLicense(u, k);
            std::cout << (upg.success ? "[+] Subscription Upgraded: " : "[!] Upgrade Failed: ") << upg.message << "\n";
            continue;
        } else if (opt == "5") {
            std::string k = EnvOrPrompt("STEROID_LICENSE_KEY", "License Key to Check");
            auto val = auth->ValidateLicense(k);
            std::cout << "[*] License Check: " << val.message << "\n" << val.rawJson << "\n";
            continue;
        } else if (opt == "0" || opt.empty()) {
            return 0;
        } else {
            continue;
        }

        if (res.success) {
            bool testFlag = (argc > 1 && std::string(argv[1]) == "--self-test");
            if (testFlag) {
                RunFeatureGateDemo(*auth);
                std::cout << "[+] Session Check: " << auth->CheckSession().success << "\n";
                auth->Logout();
                return 0;
            }
            PostLoginDashboard(*auth);
            return 0;
        }

        std::cout << "[!] Authentication Failed: " << res.message << " (" << res.errorCode << ")\n";
    }
}
