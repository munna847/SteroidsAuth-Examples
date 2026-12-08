export interface SteroidResponse<T = Record<string, unknown>> {
  success: boolean;
  message: string;
  errorCode?: string | null;
  requestId: string;
  data?: T;
}

export interface ClientConfig {
  applicationId?: string;
  name?: string;
  ownerId?: string;
  secret?: string;
  version?: string;
  baseUrl?: string;
  hwid?: string;
}

export class SteroidAuthClient {
  private applicationId?: string;
  private readonly name?: string;
  private readonly ownerId?: string;
  private readonly secret?: string;
  private readonly version: string;
  private readonly baseUrl: string;
  public readonly hwid: string;
  private accessToken: string | null = null;
  public currentUser: Record<string, unknown> | null = null;
  public publicVariables: Record<string, string> = {};

  constructor(config: ClientConfig) {
    this.applicationId = config.applicationId?.trim();
    this.name = config.name?.trim();
    this.ownerId = config.ownerId?.trim();
    this.secret = config.secret?.trim();
    this.version = (config.version || "1.0.0").trim();
    this.baseUrl = (config.baseUrl || "https://steroidsauth.pages.dev").replace(/\/+$/, "");
    this.hwid = config.hwid || `hwid_${globalThis.crypto.randomUUID().replace(/-/g, "").slice(0, 24)}`;
  }

  private identity(): Record<string, string> {
    return {
      ...(this.applicationId ? { applicationId: this.applicationId } : {}),
      ...(this.name ? { name: this.name } : {}),
      ...(this.ownerId ? { ownerId: this.ownerId } : {}),
      ...(this.secret ? { secret: this.secret } : {})
    };
  }

  async initialize(): Promise<SteroidResponse<{ applicationId?: string; name?: string; publicVariables?: Record<string, string> }>> {
    const res = await this.post<{ applicationId?: string; name?: string; publicVariables?: Record<string, string> }>("/api/v1/client/init", {
      ...this.identity(),
      version: this.version
    });
    if (res.success && res.data?.applicationId) this.applicationId = res.data.applicationId;
    if (res.success && res.data?.publicVariables) this.publicVariables = res.data.publicVariables;
    return res;
  }

  async login(username: string, password: string): Promise<SteroidResponse> {
    const res = await this.post("/api/v1/client/login", {
      ...this.identity(), username, password, hwid: this.hwid, installationId: this.hwid, version: this.version
    });
    this.applySession(res);
    return res;
  }

  async register(username: string, password: string, email?: string, licenseKey?: string): Promise<SteroidResponse> {
    const res = await this.post("/api/v1/client/register", {
      ...this.identity(), username, password, email, licenseKey, hwid: this.hwid, installationId: this.hwid, version: this.version
    });
    this.applySession(res);
    return res;
  }

  async activateLicense(licenseKey: string, username?: string): Promise<SteroidResponse> {
    const res = await this.post("/api/v1/client/license/activate", {
      ...this.identity(), licenseKey, username, hwid: this.hwid, installationId: this.hwid, version: this.version
    });
    this.applySession(res);
    return res;
  }

  upgradeLicense(username: string, licenseKey: string): Promise<SteroidResponse> {
    return this.post("/api/v1/client/license/upgrade", { ...this.identity(), username, licenseKey, hwid: this.hwid, installationId: this.hwid });
  }

  checkSession(): Promise<SteroidResponse> {
    return this.post("/api/v1/client/session/check", {}, true);
  }

  getSubscriptions(): Promise<SteroidResponse> {
    return this.post("/api/v1/client/subscription/validate", {}, true);
  }

  getVariable(key: string): Promise<SteroidResponse> {
    return this.post("/api/v1/client/variables/get", { ...this.identity(), key }, Boolean(this.accessToken));
  }

  async logout(): Promise<SteroidResponse> {
    const res = await this.post("/api/v1/client/logout", {}, true);
    this.accessToken = null;
    this.currentUser = null;
    return res;
  }

  private applySession(res: SteroidResponse): void {
    if (res.success && res.data) {
      this.accessToken = (res.data.accessToken as string) || null;
      this.currentUser = (res.data.user as Record<string, unknown>) || null;
    }
  }

  private async post<T = Record<string, unknown>>(path: string, body: unknown, auth = false): Promise<SteroidResponse<T>> {
    const headers: Record<string, string> = { "Content-Type": "application/json", "User-Agent": "SteroidAuth-TSSDK/1.0" };
    if (auth && this.accessToken) headers.Authorization = `Bearer ${this.accessToken}`;
    const res = await fetch(`${this.baseUrl}${path}`, { method: "POST", headers, body: JSON.stringify(body) });
    return (await res.json()) as SteroidResponse<T>;
  }
}
