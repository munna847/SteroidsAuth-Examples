import com.steroidauth.sdk.SteroidAuthClient
import java.util.Scanner

fun ask(sc: Scanner, env: String, label: String, def: String = ""): String {
    val e = System.getenv(env)
    if (!e.isNullOrBlank()) return e.trim()
    print(if (def.isEmpty()) "$label: " else "$label [$def]: ")
    val v = sc.nextLine().trim()
    return v.ifEmpty { def }
}

fun main() {
    val sc = Scanner(System.`in`)
    println("================================================")
    println("   Steroid Auth — Official Kotlin Client        ")
    println("   Endpoint: https://steroidsauth.pages.dev     ")
    println("================================================")

    val baseUrl = ask(sc, "STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev")
    val appName = ask(sc, "STEROID_APP_NAME", "App Name (blank for Public App ID)")
    val client = if (appName.isNotEmpty()) {
        SteroidAuthClient(appName, ask(sc, "STEROID_OWNER_ID", "Owner ID"), ask(sc, "STEROID_APP_SECRET", "Secret"), "1.0.0", baseUrl)
    } else {
        SteroidAuthClient(ask(sc, "STEROID_APP_ID", "Public App ID (app_...)"), "1.0.0", baseUrl)
    }

    val init = client.initialize()
    println("[+] Init -> $init")
    if (!init.contains("\"success\":true")) return

    println("\n[1] Login | [2] Register | [3] License Only | [4] Upgrade")
    val opt = sc.nextLine().trim()
    val res = when (opt) {
        "1" -> client.login(ask(sc, "STEROID_USERNAME", "Username"), ask(sc, "STEROID_PASSWORD", "Password"))
        "2" -> client.register(ask(sc, "STEROID_USERNAME", "Username"), ask(sc, "STEROID_PASSWORD", "Password"), ask(sc, "STEROID_EMAIL", "Email"), ask(sc, "STEROID_LICENSE_KEY", "License"))
        "4" -> { println(client.upgradeLicense(ask(sc, "STEROID_USERNAME", "Username"), ask(sc, "STEROID_LICENSE_KEY", "Upgrade Key"))); return }
        else -> client.activateLicense(ask(sc, "STEROID_LICENSE_KEY", "License Key"))
    }
    println("[*] Auth -> $res")
    if (res.contains("\"success\":true")) {
        println("[+] Session -> " + client.checkSession())
        val v = ask(sc, "STEROID_VAR", "Variable key (Enter to skip)")
        if (v.isNotEmpty()) println("[+] Var -> " + client.getVariable(v))
        client.logout()
        println("[+] Logged out cleanly.")
    }
}
