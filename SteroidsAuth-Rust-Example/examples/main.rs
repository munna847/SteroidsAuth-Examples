use steroid_auth::SteroidAuthClient;

#[tokio::main]
async fn main() -> Result<(), Box<dyn std::error::Error>> {
    let app_id = std::env::var("STEROID_APP_ID").unwrap_or_else(|_| "app_your_public_id".into());
    let lic = std::env::var("STEROID_LICENSE_KEY").unwrap_or_else(|_| "STRD-XXXX-XXXX-XXXX".into());
    let mut client = SteroidAuthClient::new(&app_id, "1.0.0", "https://steroidsauth.pages.dev");

    let init = client.initialize().await?;
    println!("Init: {} - {}", init.success, init.message);
    if init.success {
        let act = client.activate_license(&lic, None).await?;
        println!("Activate: {} - {}", act.success, act.message);
        if act.success {
            println!("Session: {:?}", client.check_session().await?);
            let _ = client.logout().await?;
        }
    }
    Ok(())
}
