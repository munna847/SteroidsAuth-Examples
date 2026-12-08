import com.steroidauth.sdk.SteroidAuthClient;
import java.util.Scanner;

public class Main {
    private static String ask(Scanner sc, String env, String label, String fallback) {
        String e = System.getenv(env);
        if (e != null && !e.isBlank()) return e.trim();
        System.out.print(fallback.isEmpty() ? label + ": " : label + " [" + fallback + "]: ");
        String v = sc.nextLine().trim();
        return v.isEmpty() ? fallback : v;
    }

    public static void main(String[] args) throws Exception {
        var sc = new Scanner(System.in);
        System.out.println("================================================");
        System.out.println("   Steroid Auth — Official Java Client          ");
        System.out.println("   Endpoint: https://steroidsauth.pages.dev     ");
        System.out.println("================================================");

        String baseUrl = ask(sc, "STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev");
        String appName = ask(sc, "STEROID_APP_NAME", "App Name (blank for Public App ID)", "");
        SteroidAuthClient client = !appName.isEmpty()
            ? new SteroidAuthClient(appName, ask(sc, "STEROID_OWNER_ID", "Owner ID", ""), ask(sc, "STEROID_APP_SECRET", "Secret", ""), "1.0.0", baseUrl)
            : new SteroidAuthClient(ask(sc, "STEROID_APP_ID", "Public App ID (app_...)", ""), "1.0.0", baseUrl);

        String init = client.initialize();
        System.out.println("[+] Init -> " + init);
        if (!init.contains("\"success\":true")) return;

        while (true) {
            System.out.println("\n[1] Login | [2] Register | [3] License Only | [4] Upgrade | [0] Exit");
            String opt = sc.nextLine().trim();
            String res;
            if (opt.equals("1")) {
                res = client.login(ask(sc, "STEROID_USERNAME", "Username", ""), ask(sc, "STEROID_PASSWORD", "Password", ""));
            } else if (opt.equals("2")) {
                res = client.register(ask(sc, "STEROID_USERNAME", "Username", ""), ask(sc, "STEROID_PASSWORD", "Password", ""), ask(sc, "STEROID_EMAIL", "Email", ""), ask(sc, "STEROID_LICENSE_KEY", "License", ""));
            } else if (opt.equals("3")) {
                res = client.activateLicense(ask(sc, "STEROID_LICENSE_KEY", "License Key", ""), null);
            } else if (opt.equals("4")) {
                System.out.println(client.upgradeLicense(ask(sc, "STEROID_USERNAME", "Username", ""), ask(sc, "STEROID_LICENSE_KEY", "License Key", "")));
                continue;
            } else if (opt.equals("0") || opt.isEmpty()) {
                return;
            } else continue;

            System.out.println("[*] Auth -> " + res);
            if (res.contains("\"success\":true")) {
                while (true) {
                    System.out.println("\n[1] Session | [2] Subscriptions | [3] Variable | [0] Logout & Exit");
                    String ch = sc.nextLine().trim();
                    if (ch.equals("1")) System.out.println(client.checkSession());
                    else if (ch.equals("2")) System.out.println(client.getSubscriptions());
                    else if (ch.equals("3")) System.out.println(client.getVariable(ask(sc, "STEROID_VAR", "Variable Key", "")));
                    else { client.logout(); System.out.println("[+] Logged out cleanly."); return; }
                }
            }
        }
    }
}
