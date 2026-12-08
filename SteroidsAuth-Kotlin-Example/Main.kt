import com.steroidauth.sdk.SteroidAuthClient

fun main() {
    val appId = System.getenv("STEROID_APP_ID") ?: "app_your_public_id"
    val lic = System.getenv("STEROID_LICENSE_KEY") ?: "STRD-XXXX-XXXX-XXXX"
    val client = SteroidAuthClient(appId, "1.0.0", "https://steroidsauth.pages.dev")
    println("Init: " + client.initialize())
    println("License: " + client.activateLicense(lic))
    println("Session: " + client.checkSession())
    println("Logout: " + client.logout())
}
