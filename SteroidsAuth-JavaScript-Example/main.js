const readline = require("readline");
const { SteroidAuthClient } = require("./index");

const rl = readline.createInterface({ input: process.stdin, output: process.stdout });
const prompt = (q) => new Promise((r) => rl.question(q, (ans) => r(ans.trim())));
async function ask(env, label, def = "") {
  if (process.env[env]) return process.env[env].trim();
  const ans = await prompt(def ? `${label} [${def}]: ` : `${label}: `);
  return ans || def;
}

async function main() {
  console.log("=== Steroid Auth — Official JavaScript Example ===");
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
  if (!init.success) { console.error("[!] Init failed:", init.message); process.exit(1); }
  console.log("[+] Connected (HWID:", auth.hwid, ")");

  console.log("\n1. Login\n2. Register\n3. License Key\n4. Upgrade Existing User");
  const opt = await prompt("Option: ");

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
  } else if (opt === "4") {
    const upg = await auth.upgradeLicense(await ask("STEROID_USERNAME", "Username"), await ask("STEROID_LICENSE_KEY", "License Key"));
    console.log(upg.success ? "[+] Upgraded:" : "[!] Failed:", upg.message);
    rl.close();
    return;
  } else {
    res = await auth.activateLicense(await ask("STEROID_LICENSE_KEY", "License Key"));
  }

  if (!res.success) { console.error("[!] Denied:", res.message); process.exit(1); }
  console.log("[+] Authenticated:", auth.currentUser);
  console.log("[+] Session:", await auth.checkSession());
  console.log("[+] Subscription:", await auth.getSubscriptions());
  await auth.logout();
  rl.close();
}

main().catch((e) => { console.error(e); rl.close(); process.exit(1); });
