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


def print_banner() -> None:
    print(r"""
   _____ _                 _     _   ___        _   _     
  / ____| |               (_)   | | / _ \      | | | |    
 | (___ | |_ ___ _ __ ___  _  __| |/ /_\ \_   _| |_| |__  
  \___ \| __/ _ \ '__/ _ \| |/ _` ||  _  | | | | __| '_ \ 
  ____) | ||  __/ | | (_) | | (_| || | | | |_| | |_| | | |
 |_____/ \__\___|_|  \___/|_|\__,_|\_| |_/\__,_|\__|_| |_|
         Official Python Client • https://steroidsauth.pages.dev
""")


def post_login_dashboard(auth: SteroidAuthClient) -> None:
    while True:
        u = auth.current_user or {}
        level = int(u.get("subscriptionLevel") or 1)
        print("\n================ USER DASHBOARD ================")
        print(f"  User      : {u.get('username')} ({u.get('email') or 'no email'})")
        print(f"  Tier      : {u.get('subscriptionTier')} (Level {level})")
        print(f"  Expires   : {'Lifetime Access' if u.get('isLifetime') else u.get('expiresAt')}")
        print(f"  HWID Lock : {u.get('hwidLock')} ({u.get('hwid') or auth.hwid})")
        print("================================================")
        print("  [1] Verify Active Session")
        print("  [2] Check Subscriptions & VIP Feature Gate")
        print("  [3] Fetch Protected Cloud Variable")
        print("  [4] List Authorized Cloud Files")
        print("  [5] Run Integration Self-Test")
        print("  [0] Logout & Exit")

        ch = input("Choice: ").strip()
        if ch == "1":
            s = auth.check_session()
            print(f"[+] Valid: {s.success} | {s.message}")
        elif ch == "2":
            sub = auth.get_subscriptions()
            print("[+] Subscription:", sub.data)
            print("[+] Standard Tier (Lvl >= 1):", "Unlocked" if level >= 1 else "Locked")
            print("[+] VIP Tier (Lvl >= 2)     :", "Unlocked" if level >= 2 else "Locked")
        elif ch == "3":
            k = input("Variable key: ").strip()
            v = auth.get_variable(k)
            print(f"[+] {k} = {(v.data or {}).get('value')}" if v.success else f"[!] {v.message}")
        elif ch == "4":
            f = auth.list_files()
            print("[+] Files:", f.data)
        elif ch == "5":
            print("[*] Self-Test:")
            print("  - Session Check :", auth.check_session().success)
            print("  - Subscription  :", auth.get_subscriptions().success)
            print("  - Cloud Files   :", auth.list_files().success)
        elif ch in ("0", ""):
            auth.logout()
            print("[+] Logged out cleanly.")
            return


def main() -> None:
    print_banner()

    # Optional hardcoded credentials (or leave blank to use STEROID_* env vars / prompts)
    preset_name = ""
    preset_owner = ""
    preset_secret = ""
    version = "1.0.0"

    base_url = ask("STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev")
    app_name = preset_name or ask("STEROID_APP_NAME", "App Name (leave blank for Public App ID mode)")

    if app_name:
        auth = SteroidAuthClient(
            name=app_name,
            owner_id=preset_owner or ask("STEROID_OWNER_ID", "Owner ID (own_...)"),
            secret=preset_secret or ask("STEROID_APP_SECRET", "App Secret (sec_...)"),
            version=version,
            base_url=base_url,
        )
    else:
        auth = SteroidAuthClient(
            application_id=ask("STEROID_APP_ID", "Public Application ID (app_...)"),
            version=version,
            base_url=base_url,
        )

    print(f"\n[*] Connecting (HWID: {auth.hwid})...")
    init = auth.initialize()
    if not init.success:
        print(f"[!] Init failed: {init.message} ({init.error_code})")
        sys.exit(1)
    print(f"[+] Initialized: {init.message} ({auth.application_id})")

    while True:
        print("\n====== AUTHENTICATION MENU ======")
        print("  [1] Login (Username & Password)")
        print("  [2] Register Account (+ Optional License)")
        print("  [3] License Key Only")
        print("  [4] Upgrade Existing User Subscription")
        print("  [5] Validate License Key (No Consume)")
        print("  [0] Exit")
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
        elif opt == "3":
            res = auth.activate_license(ask("STEROID_LICENSE_KEY", "License Key (STRD-...)"))
        elif opt == "4":
            upg = auth.upgrade_license(ask("STEROID_USERNAME", "Existing Username"), ask("STEROID_LICENSE_KEY", "Upgrade License Key"))
            print("[+] Upgraded:" if upg.success else "[!] Failed:", upg.message)
            continue
        elif opt == "5":
            val = auth.validate_license(ask("STEROID_LICENSE_KEY", "License Key to Validate"))
            print("[*] Status:", val.success, val.message, val.data)
            continue
        elif opt in ("0", ""):
            return
        else:
            continue

        if res.success:
            if "--self-test" in sys.argv:
                print("[+] Self-Test Session:", auth.check_session().success)
                auth.logout()
                return
            post_login_dashboard(auth)
            return
        print(f"[!] Auth Failed: {res.message} ({res.error_code})")


if __name__ == "__main__":
    main()
