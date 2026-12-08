import com.steroidauth.sdk.SteroidAuthClient;
import java.util.Scanner;

public class Main {
    public static void main(String[] args) throws Exception {
        var sc = new Scanner(System.in);
        System.out.println("=== Steroid Auth — Official Java Example (https://steroidsauth.pages.dev) ===");
        System.out.print("Public Application ID (app_...): ");
        String appId = sc.nextLine().trim();

        var client = new SteroidAuthClient(appId, "1.0.0", "https://steroidsauth.pages.dev");
        System.out.println("Init -> " + client.initialize());
        System.out.println("1. Login | 2. Register | 3. License Only");
        String opt = sc.nextLine().trim();

        if (opt.equals("1")) {
            System.out.print("Username: "); String u = sc.nextLine().trim();
            System.out.print("Password: "); String p = sc.nextLine().trim();
            System.out.println("Login -> " + client.login(u, p));
        } else if (opt.equals("2")) {
            System.out.print("Username: "); String u = sc.nextLine().trim();
            System.out.print("Password: "); String p = sc.nextLine().trim();
            System.out.print("License Key (optional): "); String k = sc.nextLine().trim();
            System.out.println("Register -> " + client.register(u, p, "", k));
        } else {
            System.out.print("License Key: "); String k = sc.nextLine().trim();
            System.out.println("License -> " + client.activateLicense(k, null));
        }
        System.out.println("Session -> " + client.checkSession());
        client.logout();
    }
}
