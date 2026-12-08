import readline from "readline";
import { SteroidAuthClient } from "./src";

const rl = readline.createInterface({ input: process.stdin, output: process.stdout });
let rlClosed = false;
rl.on("close", () => { rlClosed = true; });
const prompt = (q: string) => new Promise<string>((r) => {
  if (rlClosed) return r("");
  rl.question(q, (ans: string) => r(ans.trim()));
});
async function ask(env: string, label: string, def = ""): Promise<string> {
  if (process.env[env]) return process.env[env]!.trim();
  const ans = await prompt(def ? `${label} [${def}]: ` : `${label}: `);
  return ans || def;
}

async function dashboard(auth: SteroidAuthClient): Promise<void> {
  while (true) {
    const u = auth.currentUser || {};
    const lvl = Number(u.subscriptionLevel || 1);
    console.log("\n================ USER DASHBOARD ================");
    console.log(`  User      : ${u.username} (${u.email || "no email"})`);
    console.log(`  Tier      : ${u.subscriptionTier} (Level ${lvl})`);
    console.log(`  Expires   : ${u.isLifetime ? "Lifetime" : u.expiresAt}`);
    console.log(`  HWID      : ${u.hwid || auth.hwid}`);
    console.log("================================================");
    console.log("  [1] Verify Session  |  [2] Subscriptions & Tier Gate");
    console.log("  [3] Fetch Variable  |  [0] Logout & Exit");
    const ch = await prompt("Choice: ");
    if (ch === "1") console.log(await auth.checkSession());
    else if (ch === "2") {
      console.log(await auth.getSubscriptions());
      console.log(`Standard (Lvl >= 1): ${lvl >= 1} | VIP (Lvl >= 2): ${lvl >= 2}`);
    } else if (ch === "3") {
      console.log(await auth.getVariable(await prompt("Variable key: ")));
    } else if (ch === "0" || ch === "") {
      await auth.logout();
      console.log("[+] Logged out cleanly.");
      return;
    }
  }
}

async function main() {
  console.log("=== Steroid Auth — Official TypeScript Example (https://steroidsauth.pages.dev) ===");
  const baseUrl = await ask("STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev");
  const name = await ask("STEROID_APP_NAME", "App Name (leave blank for Public App ID)");
  const auth = name
    ? new SteroidAuthClient({
        name,
        ownerId: await ask("STEROID_OWNER_ID", "Owner ID (own_...)"),
        secret: await ask("STEROID_APP_SECRET", "App Secret (sec_...)"),
        version: "1.0.0",
        baseUrl
      })
    : new SteroidAuthClient({
        applicationId: await ask("STEROID_APP_ID", "Public App ID (app_...)"),
        version: "1.0.0",
        baseUrl
      });

  const init = await auth.initialize();
  if (!init.success) { console.error("Init failed:", init.message); rl.close(); return; }
  console.log("[+] Connected (HWID:", auth.hwid, ")");

  while (true) {
    console.log("\n[1] Login | [2] Register | [3] License Only | [4] Upgrade | [0] Exit");
    const opt = await ask("STEROID_OPT", "Option");
    let res;
    if (opt === "1") res = await auth.login(await ask("STEROID_USERNAME", "Username"), await ask("STEROID_PASSWORD", "Password"));
    else if (opt === "2") res = await auth.register(await ask("STEROID_USERNAME", "Username"), await ask("STEROID_PASSWORD", "Password"), await ask("STEROID_EMAIL", "Email (optional)"), await ask("STEROID_LICENSE_KEY", "License (optional)"));
    else if (opt === "3") res = await auth.activateLicense(await ask("STEROID_LICENSE_KEY", "License Key"));
    else if (opt === "4") { console.log(await auth.upgradeLicense(await ask("STEROID_USERNAME", "Username"), await ask("STEROID_LICENSE_KEY", "Upgrade Key"))); continue; }
    else if (opt === "0" || opt === "") { rl.close(); return; }
    else continue;

    if (res.success) { await dashboard(auth); rl.close(); return; }
    console.log("[!] Failed:", res.message);
  }
}

main().catch((e) => { console.error(e); rl.close(); });
