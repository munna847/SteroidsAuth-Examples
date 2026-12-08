use serde::{Deserialize, Serialize};
use serde_json::{json, Value};

#[derive(Debug, Deserialize, Serialize)]
pub struct SteroidResponse {
    pub success: bool,
    pub message: String,
    #[serde(rename = "errorCode")]
    pub error_code: Option<String>,
    #[serde(rename = "requestId")]
    pub request_id: String,
    pub data: Option<Value>,
}

pub struct SteroidAuthClient {
    application_id: String,
    name: String,
    owner_id: String,
    secret: String,
    version: String,
    base_url: String,
    hwid: String,
    access_token: Option<String>,
    http: reqwest::Client,
}

impl SteroidAuthClient {
    pub fn new(application_id: &str, version: &str, base_url: &str) -> Self {
        let url = if base_url.is_empty() { "https://steroidsauth.pages.dev" } else { base_url };
        Self {
            application_id: application_id.trim().to_string(),
            name: String::new(),
            owner_id: String::new(),
            secret: String::new(),
            version: version.trim().to_string(),
            base_url: url.trim_end_matches('/').to_string(),
            hwid: format!("hwid_{}", uuid::Uuid::new_v4().simple()),
            access_token: None,
            http: reqwest::Client::builder().user_agent("SteroidAuth-RustSDK/1.0").build().unwrap_or_else(|_| reqwest::Client::new()),
        }
    }

    pub fn with_owner_secret(name: &str, owner_id: &str, secret: &str, version: &str, base_url: &str) -> Self {
        let url = if base_url.is_empty() { "https://steroidsauth.pages.dev" } else { base_url };
        Self {
            application_id: String::new(),
            name: name.trim().to_string(),
            owner_id: owner_id.trim().to_string(),
            secret: secret.trim().to_string(),
            version: version.trim().to_string(),
            base_url: url.trim_end_matches('/').to_string(),
            hwid: format!("hwid_{}", uuid::Uuid::new_v4().simple()),
            access_token: None,
            http: reqwest::Client::builder().user_agent("SteroidAuth-RustSDK/1.0").build().unwrap_or_else(|_| reqwest::Client::new()),
        }
    }

    fn identity_json(&self) -> Value {
        json!({
            "applicationId": if self.application_id.is_empty() { None } else { Some(&self.application_id) },
            "name": if self.name.is_empty() { None } else { Some(&self.name) },
            "ownerId": if self.owner_id.is_empty() { None } else { Some(&self.owner_id) },
            "secret": if self.secret.is_empty() { None } else { Some(&self.secret) },
        })
    }

    pub async fn initialize(&self) -> Result<SteroidResponse, reqwest::Error> {
        let mut p = self.identity_json();
        p["version"] = json!(self.version);
        self.post("/api/v1/client/init", p, false).await
    }

    pub async fn activate_license(&mut self, license_key: &str, username: Option<&str>) -> Result<SteroidResponse, reqwest::Error> {
        let mut p = self.identity_json();
        p["licenseKey"] = json!(license_key);
        p["username"] = json!(username);
        p["hwid"] = json!(self.hwid);
        p["installationId"] = json!(self.hwid);
        p["version"] = json!(self.version);
        let res = self.post("/api/v1/client/license/activate", p, false).await?;
        self.capture(&res);
        Ok(res)
    }

    pub async fn login(&mut self, username: &str, password: &str) -> Result<SteroidResponse, reqwest::Error> {
        let mut p = self.identity_json();
        p["username"] = json!(username);
        p["password"] = json!(password);
        p["hwid"] = json!(self.hwid);
        p["installationId"] = json!(self.hwid);
        p["version"] = json!(self.version);
        let res = self.post("/api/v1/client/login", p, false).await?;
        self.capture(&res);
        Ok(res)
    }

    pub async fn register(&mut self, username: &str, password: &str, email: Option<&str>, license_key: Option<&str>) -> Result<SteroidResponse, reqwest::Error> {
        let mut p = self.identity_json();
        p["username"] = json!(username);
        p["password"] = json!(password);
        p["email"] = json!(email);
        p["licenseKey"] = json!(license_key);
        p["hwid"] = json!(self.hwid);
        p["installationId"] = json!(self.hwid);
        p["version"] = json!(self.version);
        let res = self.post("/api/v1/client/register", p, false).await?;
        self.capture(&res);
        Ok(res)
    }

    pub async fn upgrade_license(&self, username: &str, license_key: &str) -> Result<SteroidResponse, reqwest::Error> {
        let mut p = self.identity_json();
        p["username"] = json!(username);
        p["licenseKey"] = json!(license_key);
        self.post("/api/v1/client/license/upgrade", p, false).await
    }

    pub async fn check_session(&self) -> Result<SteroidResponse, reqwest::Error> {
        self.post("/api/v1/client/session/check", json!({}), true).await
    }

    pub async fn get_variable(&self, key: &str) -> Result<SteroidResponse, reqwest::Error> {
        let mut p = self.identity_json();
        p["key"] = json!(key);
        self.post("/api/v1/client/variables/get", p, self.access_token.is_some()).await
    }

    pub async fn logout(&mut self) -> Result<SteroidResponse, reqwest::Error> {
        let res = self.post("/api/v1/client/logout", json!({}), true).await?;
        self.access_token = None;
        Ok(res)
    }

    fn capture(&mut self, res: &SteroidResponse) {
        if res.success {
            if let Some(data) = &res.data {
                if let Some(acc) = data.get("accessToken").and_then(|v| v.as_str()) {
                    self.access_token = Some(acc.to_string());
                }
            }
        }
    }

    async fn post(&self, path: &str, body: Value, auth: bool) -> Result<SteroidResponse, reqwest::Error> {
        let mut req = self.http.post(format!("{}{}", self.base_url, path)).json(&body);
        if auth {
            if let Some(tok) = &self.access_token { req = req.bearer_auth(tok); }
        }
        req.send().await?.json::<SteroidResponse>().await
    }
}
