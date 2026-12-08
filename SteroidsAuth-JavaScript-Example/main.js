const readline = require("readline");
const { SteroidAuthClient } = require("./index");

const rl = readline.createInterface({ input: process.stdin, output: process.stdout });
let rlClosed = false;
rl.on("close", () => { rlClosed = true; });
const prompt = (q) => new Promise((r) => {
  if (rlClosed) return r("");
  rl.question(q, (ans) => r(ans.trim()));
});
async function ask(env, label, def = "") {
  if (process.env[env]) return process.env[env].trim();
  const ans = await prompt(def ? `${label} [${def}]: ` : `${label}: `);
  return ans || def;
}

async function dashboard(auth) {
  while (true) {
    const u = auth.currentUser || {};
    const lvl = Number(u.subscriptionLevel || 1);
    console.log("\n================ USER DASHBOARD ================");
    console.log(`  User      : ${u.username} (${u.email || "no email"})`);
    console.log(`  Tier      : ${u.subscriptionTier} (Level ${lvl})`);
    console.log(`  Expires   : ${u.isLifetime ? "Lifetime Access" : u.expiresAt}`);
    console.log(`  HWID Lock : ${u.hwidLock} (${u.hwid || auth.hwid})`);
    console.log("================================================");
    console.log("  [1] Verify Session  |  [2] Subscriptions & Tier Gate");
    console.log("  [3] Fetch Variable  |  [4] List Files");
    console.log("  [5] Run Self-Test   |  [0] Logout & Exit");
    const ch = await prompt("Choice: ");
    if (ch === "1") {
      console.log(await auth.checkSession());
    } else if (ch === "2") {
      console.log(await auth.getSubscriptions());
      console.log(`Standard (Lvl >= 1): ${lvl >= 1} | VIP (Lvl >= 2): ${lvl >= 2}`);
    } else if (ch === "3") {
      const k = await prompt("Variable key: ");
      console.log(await auth.getVariable(k));
    } else if (ch === "4") {
      const hdr = auth.accessToken ? { Authorization: `Bearer ${auth.accessToken}` } : {};
      const f = await fetch(`${auth.baseUrl}/api/v1/client/files`, { headers: hdr });
      console.log(await f.json());
    } else if (ch === "5") {
      console.log("Session:", (await auth.checkSession()).success, "| Sub:", (await auth.getSubscriptions()).success);
    } else if (ch === "0" || ch === "") {
      await auth.logout();
      console.log("[+] Logged out.");
      return;
    }
  }
}

async function main() {
  console.log("================================================");
  console.log("  Steroid Auth — Official JavaScript Client     ");
  console.log("  Endpoint: https://steroidsauth.pages.dev      ");
  console.log("================================================\n");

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
  if (!init.success) { console.error("[!] Init failed:", init.message); rl.close(); process.exit(1); }
  console.log("[+] Connected (HWID:", auth.hwid, ")");

  while (true) {
    console.log("\n[1] Login | [2] Register | [3] License Only | [4] Upgrade | [5] Validate Key | [0] Exit");
    const opt = await ask("STEROID_OPT", "Option");
    let res;
    if (opt === "1") {
      res = await auth.login(await ask("STEROID_USERNAME", "Username"), await ask("STEROID_PASSWORD", "Password"));
    } else if (opt === "2") {
      res = await auth.register(
        await ask("STEROID_USERNAME", "Username"),
        await ask("STEROID_PASSWORD", "Password"),
        (await ask("STEROID_EMAIL", "Email (optional)")) || null,
        (await ask("STEROID_LICENSE_KEY", "License (optional)")) || null
      );
    } else if (opt === "3") {
      res = await auth.activateLicense(await ask("STEROID_LICENSE_KEY", "License Key"));
    } else if (opt === "4") {
      const upg = await auth.upgradeLicense(await ask("STEROID_USERNAME", "Username"), await ask("STEROID_LICENSE_KEY", "Upgrade License Key"));
      console.log(upg.success ? "[+] Upgraded:" : "[!] Failed:", upg.message);
      continue;
    } else if (opt === "5") {
      console.log(await auth.validateLicense(await ask("STEROID_LICENSE_KEY", "License Key")));
      continue;
    } else if (opt === "0" || opt === "") {
      rl.close();
      return;
    } else continue;

    if (res.success) {
      if (process.argv.includes("--self-test")) {
        console.log("[+] Self-test session:", (await auth.checkSession()).success);
        await auth.logout();
        rl.close();
        return;
      }
      await dashboard(auth);
      rl.close();
      return;
    }
    console.log("[!] Denied:", res.message);
  }
}

main().catch((e) => { console.error(e); rl.close(); process.exit(1); });
