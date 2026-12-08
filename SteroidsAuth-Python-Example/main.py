import os
import sys
from steroid_auth import SteroidAuthClient


def ask(env_key: str, prompt: str, default: str = "") -> str:
    val = os.environ.get(env_key, "").strip()
    if val:
        return val
    suffix = f" [{default}]" if default else ""
    entered = input(f"{prompt}{suffix}: ").strip()
    return entered or default


def main() -> None:
    print("==========================================")
    print("   Steroid Auth — Official Python Client  ")
    print("   Endpoint: https://steroidsauth.pages.dev")
    print("==========================================\n")

    base_url = ask("STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev")
    app_name = ask("STEROID_APP_NAME", "App Name (leave blank for Public App ID mode)")

    if app_name:
        auth = SteroidAuthClient(
            name=app_name,
            owner_id=ask("STEROID_OWNER_ID", "Owner ID (own_...)"),
            secret=ask("STEROID_APP_SECRET", "App Secret (sec_...)"),
            version="1.0.0",
            base_url=base_url,
        )
    else:
        auth = SteroidAuthClient(
            application_id=ask("STEROID_APP_ID", "Public Application ID (app_...)"),
            version="1.0.0",
            base_url=base_url,
        )

    print(f"\nConnecting (HWID: {auth.hwid})...")
    init = auth.initialize()
    if not init.success:
        print(f"[!] Init failed: {init.message} ({init.error_code})")
        sys.exit(1)
    print(f"[+] Initialized: {init.message}")

    print("\n1. Login\n2. Register\n3. License Key Only\n4. Upgrade Existing User")
    opt = input("Select Option: ").strip()

    if opt == "1":
        res = auth.login(ask("STEROID_USERNAME", "Username"), ask("STEROID_PASSWORD", "Password"))
    elif opt == "2":
        res = auth.register(
            ask("STEROID_USERNAME", "Username"),
            ask("STEROID_PASSWORD", "Password"),
            ask("STEROID_EMAIL", "Email (optional)") or None,
            ask("STEROID_LICENSE_KEY", "License Key (optional)") or None,
        )
    elif opt == "4":
        upg = auth.upgrade_license(ask("STEROID_USERNAME", "Username"), ask("STEROID_LICENSE_KEY", "Upgrade Key"))
        print("[+] Upgraded:" if upg.success else "[!] Failed:", upg.message)
        return
    else:
        res = auth.activate_license(ask("STEROID_LICENSE_KEY", "License Key (STRD-...)"))

    if not res.success:
        print(f"[!] Auth Failed: {res.message} ({res.error_code})")
        sys.exit(1)

    u = auth.current_user or {}
    print("\n[+] Authenticated!")
    print("    Username :", u.get("username"))
    print("    Tier     :", u.get("subscriptionTier"))
    print("    Lifetime :", u.get("isLifetime"))
    print("    Expires  :", "Never" if u.get("isLifetime") else u.get("expiresAt"))
    print("    HWID Lock:", u.get("hwidLock"), u.get("hwid"))

    print("[+] Session Check:", auth.check_session().message)
    print("[+] Subscription :", auth.get_subscriptions().message)
    var_key = input("\nVariable key to fetch (or Enter to skip): ").strip()
    if var_key:
        print("[+] Variable:", auth.get_variable(var_key))
    auth.logout()
    print("[+] Logged out cleanly.")


if __name__ == "__main__":
    main()
