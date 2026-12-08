import readline from "readline";
import { SteroidAuthClient } from "./src";

const rl = readline.createInterface({ input: process.stdin, output: process.stdout });
const prompt = (q: string) => new Promise<string>((r) => rl.question(q, (ans: string) => r(ans.trim())));

async function main() {
  console.log("=== Steroid Auth — Official TypeScript Example ===");
  const appId = process.env.STEROID_APP_ID || (await prompt("Public App ID (app_...): "));
  const auth = new SteroidAuthClient({ applicationId: appId, version: "1.0.0", baseUrl: "https://steroidsauth.pages.dev" });
  const init = await auth.initialize();
  if (!init.success) { console.error("Init failed:", init.message); rl.close(); return; }

  const key = process.env.STEROID_LICENSE_KEY || (await prompt("License Key (STRD-...): "));
  const res = await auth.activateLicense(key);
  console.log("Auth:", res);
  if (res.success) {
    console.log("Session:", await auth.checkSession());
    await auth.logout();
  }
  rl.close();
}

main().catch((e) => { console.error(e); rl.close(); });
