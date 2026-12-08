package steroidauth

import (
	"bytes"
	"context"
	"encoding/json"
	"fmt"
	"io"
	"net/http"
	"strings"
	"time"
)

type Response struct {
	Success   bool                   `json:"success"`
	Message   string                 `json:"message"`
	ErrorCode string                 `json:"errorCode"`
	RequestId string                 `json:"requestId"`
	Data      map[string]interface{} `json:"data"`
}

type Client struct {
	ApplicationId string
	Name          string
	OwnerId       string
	Secret        string
	Version       string
	BaseURL       string
	HWID          string
	AccessToken   string
	HTTP          *http.Client
}

func NewClient(applicationId, version, baseURL string) *Client {
	if baseURL == "" {
		baseURL = "https://steroidsauth.pages.dev"
	}
	return &Client{
		ApplicationId: strings.TrimSpace(applicationId),
		Version:       strings.TrimSpace(version),
		BaseURL:       strings.TrimRight(baseURL, "/"),
		HWID:          fmt.Sprintf("hwid_go_%d", time.Now().UnixNano()),
		HTTP:          &http.Client{Timeout: 20 * time.Second},
	}
}

func NewClientWithSecret(name, ownerId, secret, version, baseURL string) *Client {
	if baseURL == "" {
		baseURL = "https://steroidsauth.pages.dev"
	}
	return &Client{
		Name:    strings.TrimSpace(name),
		OwnerId: strings.TrimSpace(ownerId),
		Secret:  strings.TrimSpace(secret),
		Version: strings.TrimSpace(version),
		BaseURL: strings.TrimRight(baseURL, "/"),
		HWID:    fmt.Sprintf("hwid_go_%d", time.Now().UnixNano()),
		HTTP:    &http.Client{Timeout: 20 * time.Second},
	}
}

func (c *Client) withIdentity(body map[string]any) map[string]any {
	if c.ApplicationId != "" { body["applicationId"] = c.ApplicationId }
	if c.Name != "" { body["name"] = c.Name }
	if c.OwnerId != "" { body["ownerId"] = c.OwnerId }
	if c.Secret != "" { body["secret"] = c.Secret }
	return body
}

func (c *Client) Initialize(ctx context.Context) (*Response, error) {
	res, err := c.post(ctx, "/api/v1/client/init", c.withIdentity(map[string]any{"version": c.Version}), false)
	if res != nil && res.Success && res.Data != nil {
		if id, ok := res.Data["applicationId"].(string); ok && id != "" { c.ApplicationId = id }
	}
	return res, err
}

func (c *Client) Login(ctx context.Context, username, password string) (*Response, error) {
	res, err := c.post(ctx, "/api/v1/client/login", c.withIdentity(map[string]any{
		"username": username, "password": password, "hwid": c.HWID, "installationId": c.HWID, "version": c.Version,
	}), false)
	c.capture(res)
	return res, err
}

func (c *Client) Register(ctx context.Context, username, password, email, licenseKey string) (*Response, error) {
	res, err := c.post(ctx, "/api/v1/client/register", c.withIdentity(map[string]any{
		"username": username, "password": password, "email": email, "licenseKey": licenseKey,
		"hwid": c.HWID, "installationId": c.HWID, "version": c.Version,
	}), false)
	c.capture(res)
	return res, err
}

func (c *Client) ActivateLicense(ctx context.Context, licenseKey, username string) (*Response, error) {
	res, err := c.post(ctx, "/api/v1/client/license/activate", c.withIdentity(map[string]any{
		"licenseKey": licenseKey, "username": username, "hwid": c.HWID, "installationId": c.HWID, "version": c.Version,
	}), false)
	c.capture(res)
	return res, err
}

func (c *Client) UpgradeLicense(ctx context.Context, username, licenseKey string) (*Response, error) {
	return c.post(ctx, "/api/v1/client/license/upgrade", c.withIdentity(map[string]any{
		"username": username, "licenseKey": licenseKey, "hwid": c.HWID, "installationId": c.HWID,
	}), false)
}

func (c *Client) CheckSession(ctx context.Context) (*Response, error) {
	return c.post(ctx, "/api/v1/client/session/check", map[string]any{}, true)
}

func (c *Client) GetSubscriptions(ctx context.Context) (*Response, error) {
	return c.post(ctx, "/api/v1/client/subscription/validate", map[string]any{}, true)
}

func (c *Client) GetVariable(ctx context.Context, key string) (*Response, error) {
	return c.post(ctx, "/api/v1/client/variables/get", c.withIdentity(map[string]any{"key": key}), c.AccessToken != "")
}

func (c *Client) Logout(ctx context.Context) (*Response, error) {
	res, err := c.post(ctx, "/api/v1/client/logout", map[string]any{}, true)
	c.AccessToken = ""
	return res, err
}

func (c *Client) capture(res *Response) {
	if res != nil && res.Success && res.Data != nil {
		if tok, ok := res.Data["accessToken"].(string); ok { c.AccessToken = tok }
	}
}

func (c *Client) post(ctx context.Context, path string, body map[string]any, auth bool) (*Response, error) {
	raw, _ := json.Marshal(body)
	req, err := http.NewRequestWithContext(ctx, http.MethodPost, c.BaseURL+path, bytes.NewReader(raw))
	if err != nil { return nil, err }
	req.Header.Set("Content-Type", "application/json")
	req.Header.Set("User-Agent", "SteroidAuth-GoSDK/1.0")
	if auth && c.AccessToken != "" { req.Header.Set("Authorization", "Bearer "+c.AccessToken) }
	resp, err := c.HTTP.Do(req)
	if err != nil { return nil, err }
	defer resp.Body.Close()
	data, _ := io.ReadAll(resp.Body)
	var out Response
	_ = json.Unmarshal(data, &out)
	return &out, nil
}
