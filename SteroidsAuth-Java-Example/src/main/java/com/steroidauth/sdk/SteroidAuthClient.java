package com.steroidauth.sdk;

import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.util.UUID;

public class SteroidAuthClient {
    private final String applicationId;
    private final String name;
    private final String ownerId;
    private final String secret;
    private final String version;
    private final String baseUrl;
    private final String hwid;
    private final HttpClient http;
    private String accessToken;

    public SteroidAuthClient(String applicationId, String version, String baseUrl) {
        this.applicationId = applicationId.trim();
        this.name = "";
        this.ownerId = "";
        this.secret = "";
        this.version = version.trim();
        this.baseUrl = (baseUrl == null || baseUrl.isBlank() ? "https://steroidsauth.pages.dev" : baseUrl).replaceAll("/+$", "");
        this.hwid = "hwid_" + UUID.randomUUID().toString().replace("-", "").substring(0, 24);
        this.http = HttpClient.newBuilder().connectTimeout(Duration.ofSeconds(15)).build();
    }

    public SteroidAuthClient(String name, String ownerId, String secret, String version, String baseUrl) {
        this.applicationId = "";
        this.name = name.trim();
        this.ownerId = ownerId.trim();
        this.secret = secret.trim();
        this.version = version.trim();
        this.baseUrl = (baseUrl == null || baseUrl.isBlank() ? "https://steroidsauth.pages.dev" : baseUrl).replaceAll("/+$", "");
        this.hwid = "hwid_" + UUID.randomUUID().toString().replace("-", "").substring(0, 24);
        this.http = HttpClient.newBuilder().connectTimeout(Duration.ofSeconds(15)).build();
    }

    private String idPrefix() {
        var sb = new StringBuilder();
        if (!applicationId.isEmpty()) sb.append("\"applicationId\":\"").append(esc(applicationId)).append("\",");
        if (!name.isEmpty()) sb.append("\"name\":\"").append(esc(name)).append("\",");
        if (!ownerId.isEmpty()) sb.append("\"ownerId\":\"").append(esc(ownerId)).append("\",");
        if (!secret.isEmpty()) sb.append("\"secret\":\"").append(esc(secret)).append("\",");
        return sb.toString();
    }

    public String initialize() throws Exception {
        return post("/api/v1/client/init", String.format("{%s\"version\":\"%s\"}", idPrefix(), esc(version)), false);
    }

    public String activateLicense(String licenseKey, String username) throws Exception {
        String resp = post("/api/v1/client/license/activate",
            String.format("{%s\"licenseKey\":\"%s\",\"username\":\"%s\",\"hwid\":\"%s\",\"installationId\":\"%s\",\"version\":\"%s\"}",
                idPrefix(), esc(licenseKey), esc(username == null ? "" : username), esc(hwid), esc(hwid), esc(version)), false);
        captureToken(resp);
        return resp;
    }

    public String login(String username, String password) throws Exception {
        String resp = post("/api/v1/client/login",
            String.format("{%s\"username\":\"%s\",\"password\":\"%s\",\"hwid\":\"%s\",\"installationId\":\"%s\",\"version\":\"%s\"}",
                idPrefix(), esc(username), esc(password), esc(hwid), esc(hwid), esc(version)), false);
        captureToken(resp);
        return resp;
    }

    public String register(String username, String password, String email, String licenseKey) throws Exception {
        String resp = post("/api/v1/client/register",
            String.format("{%s\"username\":\"%s\",\"password\":\"%s\",\"email\":\"%s\",\"licenseKey\":\"%s\",\"hwid\":\"%s\",\"installationId\":\"%s\",\"version\":\"%s\"}",
                idPrefix(), esc(username), esc(password), esc(email == null ? "" : email), esc(licenseKey == null ? "" : licenseKey), esc(hwid), esc(hwid), esc(version)), false);
        captureToken(resp);
        return resp;
    }

    public String upgradeLicense(String username, String licenseKey) throws Exception {
        return post("/api/v1/client/license/upgrade",
            String.format("{%s\"username\":\"%s\",\"licenseKey\":\"%s\"}", idPrefix(), esc(username), esc(licenseKey)), false);
    }

    public String checkSession() throws Exception { return post("/api/v1/client/session/check", "{}", true); }
    public String getSubscriptions() throws Exception { return post("/api/v1/client/subscription/validate", "{}", true); }
    public String getVariable(String key) throws Exception {
        return post("/api/v1/client/variables/get", String.format("{%s\"key\":\"%s\"}", idPrefix(), esc(key)), accessToken != null);
    }
    public String logout() throws Exception {
        String resp = post("/api/v1/client/logout", "{}", true);
        accessToken = null;
        return resp;
    }

    private void captureToken(String json) {
        var m = java.util.regex.Pattern.compile("\"accessToken\":\"([^\"]+)\"").matcher(json);
        if (m.find()) accessToken = m.group(1);
    }

    private String post(String path, String jsonBody, boolean auth) throws Exception {
        var builder = HttpRequest.newBuilder().uri(URI.create(baseUrl + path)).header("User-Agent", "SteroidAuth-JavaSDK/1.0").header("Content-Type", "application/json").POST(HttpRequest.BodyPublishers.ofString(jsonBody));
        if (auth && accessToken != null) builder.header("Authorization", "Bearer " + accessToken);
        HttpResponse<String> response = http.send(builder.build(), HttpResponse.BodyHandlers.ofString());
        return response.body();
    }

    private static String esc(String s) { return s.replace("\\", "\\\\").replace("\"", "\\\""); }
}
