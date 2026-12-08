const crypto = require("crypto");

class SteroidAuthClient {
  constructor({ applicationId, name, ownerId, secret, version = "1.0.0", baseUrl = "https://steroidsauth.pages.dev", hwid } = {}) {
    this.applicationId = applicationId ? String(applicationId).trim() : "";
    this.name = name ? String(name).trim() : "";
    this.ownerId = ownerId ? String(ownerId).trim() : "";
    this.secret = secret ? String(secret).trim() : "";
    this.version = String(version).trim();
    this.baseUrl = baseUrl.replace(/\/+$/, "");
    this.hwid = hwid || "hwid_" + crypto.randomUUID().replace(/-/g, "").slice(0, 24);
    this.accessToken = null;
    this.refreshToken = null;
    this.currentUser = null;
    this.publicVariables = {};
  }

  _identity() {
    return {
      ...(this.applicationId ? { applicationId: this.applicationId } : {}),
      ...(this.name ? { name: this.name } : {}),
      ...(this.ownerId ? { ownerId: this.ownerId } : {}),
      ...(this.secret ? { secret: this.secret } : {})
    };
  }

  async initialize() {
    const res = await this._post("/api/v1/client/init", { ...this._identity(), version: this.version });
    if (res?.success && res?.data) {
      if (res.data.applicationId) this.applicationId = res.data.applicationId;
      if (res.data.publicVariables) this.publicVariables = res.data.publicVariables;
    }
    return res;
  }

  async login(username, password) {
    const res = await this._post("/api/v1/client/login", {
      ...this._identity(), username, password, hwid: this.hwid, installationId: this.hwid, version: this.version
    });
    this._applySession(res);
    return res;
  }

  async register(username, password, email = null, licenseKey = null) {
    const res = await this._post("/api/v1/client/register", {
      ...this._identity(), username, password, email, licenseKey, hwid: this.hwid, installationId: this.hwid, version: this.version
    });
    this._applySession(res);
    return res;
  }

  async activateLicense(licenseKey, username = null) {
    const res = await this._post("/api/v1/client/license/activate", {
      ...this._identity(), licenseKey, username, hwid: this.hwid, installationId: this.hwid, version: this.version
    });
    this._applySession(res);
    return res;
  }

  upgradeLicense(username, licenseKey) {
    return this._post("/api/v1/client/license/upgrade", {
      ...this._identity(), username, licenseKey, hwid: this.hwid, installationId: this.hwid
    });
  }

  validateLicense(licenseKey) {
    return this._post("/api/v1/client/license/validate", { ...this._identity(), licenseKey, hwid: this.hwid });
  }

  checkSession() {
    return this._post("/api/v1/client/session/check", {}, true);
  }

  getSubscriptions() {
    return this._post("/api/v1/client/subscription/validate", {}, true);
  }

  getVariable(key) {
    return this._post("/api/v1/client/variables/get", { ...this._identity(), key }, Boolean(this.accessToken));
  }

  async logout() {
    const res = await this._post("/api/v1/client/logout", {}, true);
    this.accessToken = null;
    this.refreshToken = null;
    this.currentUser = null;
    return res;
  }

  _applySession(res) {
    if (res?.success && res?.data) {
      this.accessToken = res.data.accessToken;
      this.refreshToken = res.data.refreshToken;
      this.currentUser = res.data.user;
    }
  }

  async _post(path, body, auth = false) {
    const headers = { "Content-Type": "application/json", "User-Agent": "SteroidAuth-JSSDK/1.0" };
    if (auth && this.accessToken) headers.Authorization = `Bearer ${this.accessToken}`;
    const res = await fetch(`${this.baseUrl}${path}`, { method: "POST", headers, body: JSON.stringify(body) });
    return res.json();
  }
}

module.exports = { SteroidAuthClient };
