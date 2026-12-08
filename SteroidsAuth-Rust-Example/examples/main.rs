use std::io::{self, Write};
use steroid_auth::SteroidAuthClient;

fn prompt(label: &str, default: &str) -> String {
    if default.is_empty() { print!("{}: ", label); } else { print!("{} [{}]: ", label, default); }
    let _ = io::stdout().flush();
    let mut s = String::new();
    let _ = io::stdin().read_line(&mut s);
    let t = s.trim().to_string();
    if t.is_empty() { default.to_string() } else { t }
}

#[tokio::main]
async fn main() -> Result<(), Box<dyn std::error::Error>> {
    println!("================================================");
    println!("   Steroid Auth — Official Rust Client          ");
    println!("   Endpoint: https://steroidsauth.pages.dev     ");
    println!("================================================");

    let base_url = std::env::var("STEROID_API_URL").unwrap_or_else(|_| "https://steroidsauth.pages.dev".into());
    let app_name = std::env::var("STEROID_APP_NAME").unwrap_or_else(|_| prompt("App Name (leave blank for Public App ID)", ""));
    let mut client = if !app_name.is_empty() {
        let owner = std::env::var("STEROID_OWNER_ID").unwrap_or_else(|_| prompt("Owner ID", ""));
        let secret = std::env::var("STEROID_APP_SECRET").unwrap_or_else(|_| prompt("App Secret", ""));
        SteroidAuthClient::with_owner_secret(&app_name, &owner, &secret, "1.0.0", &base_url)
    } else {
        let app_id = std::env::var("STEROID_APP_ID").unwrap_or_else(|_| prompt("Public App ID (app_...)", ""));
        SteroidAuthClient::new(&app_id, "1.0.0", &base_url)
    };

    let init = client.initialize().await?;
    println!("[+] Init: {} — {}", init.success, init.message);
    if !init.success { return Ok(()); }

    println!("\n[1] Login | [2] Register | [3] License Only | [4] Upgrade");
    let opt = prompt("Option", "3");
    let res = match opt.as_str() {
        "1" => client.login(&prompt("Username", ""), &prompt("Password", "")).await?,
        "2" => client.register(&prompt("Username", ""), &prompt("Password", ""), None, Some(&prompt("License (optional)", ""))).await?,
        "4" => {
            let upg = client.upgrade_license(&prompt("Username", ""), &prompt("Upgrade Key", "")).await?;
            println!("Upgrade: {} — {}", upg.success, upg.message);
            return Ok(());
        }
        _ => client.activate_license(&prompt("License Key", ""), None).await?,
    };

    println!("[*] Auth: {} — {}", res.success, res.message);
    if res.success {
        println!("[+] Session: {:?}", client.check_session().await?);
        let var_key = prompt("Fetch Variable (Enter to skip)", "");
        if !var_key.is_empty() {
            println!("[+] Variable: {:?}", client.get_variable(&var_key).await?);
        }
        let _ = client.logout().await?;
        println!("[+] Logged out cleanly.");
    }
    Ok(())
}
