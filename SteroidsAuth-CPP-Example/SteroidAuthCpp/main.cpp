#ifndef _CRT_SECURE_NO_WARNINGS
#define _CRT_SECURE_NO_WARNINGS
#endif
#include "SteroidAuth.hpp"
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

int main() {
    std::cout << "==========================================\n";
    std::cout << "   Steroid Auth — Official C++ Example    \n";
    std::cout << "   Endpoint: https://steroidsauth.pages.dev\n";
    std::cout << "==========================================\n\n";

    // Option A: Replace these directly OR set env vars STEROID_APP_NAME, STEROID_OWNER_ID, STEROID_APP_SECRET
    // Option B: Or pass STEROID_APP_ID if using Public Application ID mode
    std::string baseUrl = EnvOrPrompt("STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev");
    std::string appName = EnvOrPrompt("STEROID_APP_NAME", "App Name (leave blank for Public App ID mode)");

    std::unique_ptr<steroid::SteroidAuthClient> auth;
    if (!appName.empty()) {
        std::string ownerId = EnvOrPrompt("STEROID_OWNER_ID", "Owner ID (own_...)");
        std::string secret = EnvOrPrompt("STEROID_APP_SECRET", "App Secret (sec_...)");
        auth = std::make_unique<steroid::SteroidAuthClient>(appName, ownerId, secret, "1.0.0", baseUrl);
    } else {
        std::string appId = EnvOrPrompt("STEROID_APP_ID", "Public Application ID (app_...)");
        auth = std::make_unique<steroid::SteroidAuthClient>(appId, "1.0.0", baseUrl);
    }

    std::cout << "\nConnecting (HWID: " << auth->Hwid() << ")...\n";
    auto init = auth->Initialize();
    if (!init.success) {
        std::cerr << "[!] Init failed: " << init.message << " (" << init.errorCode << ")\n";
        return 1;
    }
    std::cout << "[+] Initialized: " << init.message << "\n";

    std::cout << "\nChoose Option:\n"
              << "  [1] Login (Username & Password)\n"
              << "  [2] Register (Optional License Key)\n"
              << "  [3] License Key Only\n"
              << "  [4] Upgrade Existing User with License\n"
              << "Selection: ";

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
    } else if (opt == "4") {
        std::string u = EnvOrPrompt("STEROID_USERNAME", "Existing Username");
        std::string k = EnvOrPrompt("STEROID_LICENSE_KEY", "Upgrade License Key");
        res = auth->UpgradeLicense(u, k);
        std::cout << (res.success ? "[+] Upgraded: " : "[!] Failed: ") << res.message << "\n";
        return res.success ? 0 : 1;
    } else {
        std::string k = EnvOrPrompt("STEROID_LICENSE_KEY", "License Key (STRD-...)");
        res = auth->ActivateLicense(k);
    }

    if (!res.success) {
        std::cerr << "[!] Auth Failed: " << res.message << " (" << res.errorCode << ")\n";
        return 1;
    }

    std::cout << "\n[+] Authenticated!\n"
              << "    Username : " << res.user.username << "\n"
              << "    Tier     : " << res.user.subscriptionTier << "\n"
              << "    Lifetime : " << (res.user.isLifetime ? "Yes" : "No") << "\n"
              << "    Expires  : " << (res.user.expiresAt.empty() ? "Never" : res.user.expiresAt) << "\n"
              << "    HWID Lock: " << (res.user.hwidLock ? "Enabled" : "Disabled") << "\n";

    auto sess = auth->CheckSession();
    std::cout << "[+] Session Check: " << (sess.success ? "VALID" : sess.message) << "\n";

    auto sub = auth->GetSubscriptions();
    std::cout << "[+] Subscription : " << sub.message << "\n";

    std::string varVal = auth->GetVariable("WELCOME_MSG");
    if (!varVal.empty()) std::cout << "[+] Variable WELCOME_MSG: " << varVal << "\n";

    auth->Logout();
    std::cout << "[+] Logged out cleanly.\n";
    return 0;
}
