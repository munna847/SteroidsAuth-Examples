#pragma once
#include <string>
#include <vector>
#include <sstream>
#include <iomanip>
#include <cctype>

#ifdef _WIN32
#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <winhttp.h>
#pragma comment(lib, "winhttp.lib")
#pragma comment(lib, "advapi32.lib")
#endif

namespace steroid {

struct UserInfo {
    std::string id;
    std::string username;
    std::string email;
    std::string subscriptionTier;
    int subscriptionLevel = 0;
    std::string expiresAt;
    std::string hwid;
    bool isLifetime = false;
    bool hwidLock = true;
};

struct SteroidResult {
    bool success = false;
    std::string message;
    std::string errorCode;
    std::string requestId;
    std::string rawJson;
    UserInfo user;
};

class SteroidAuthClient {
public:
    SteroidAuthClient(
        std::string name,
        std::string ownerId,
        std::string secret,
        std::string version,
        std::string baseUrl = "https://steroidsauth.pages.dev",
        std::string hwid = "")
        : name_(std::move(name)),
          ownerId_(std::move(ownerId)),
          secret_(std::move(secret)),
          version_(std::move(version)),
          baseUrl_(TrimTrailingSlash(std::move(baseUrl))),
          hwid_(hwid.empty() ? GetSystemHwid() : std::move(hwid)) {}

    static SteroidAuthClient FromAppId(
        std::string applicationId,
        std::string version = "1.0.0",
        std::string baseUrl = "https://steroidsauth.pages.dev",
        std::string hwid = "") {
        SteroidAuthClient c("", "", "", std::move(version), std::move(baseUrl), std::move(hwid));
        c.appId_ = std::move(applicationId);
        return c;
    }

    SteroidAuthClient(
        std::string applicationId,
        std::string version,
        std::string baseUrl)
        : appId_(std::move(applicationId)),
          version_(std::move(version)),
          baseUrl_(TrimTrailingSlash(std::move(baseUrl))),
          hwid_(GetSystemHwid()) {}

    const std::string& Hwid() const { return hwid_; }
    const std::string& ApplicationId() const { return appId_; }
    const UserInfo& CurrentUser() const { return currentUser_; }
    bool IsAuthenticated() const { return !accessToken_.empty(); }

    bool HasSubscriptionLevel(int requiredLevel) const {
        return IsAuthenticated() && currentUser_.subscriptionLevel >= requiredLevel;
    }

    SteroidResult Initialize() {
        std::string json = "{" + IdentityFields() + "\"version\":\"" + Escape(version_) + "\"}";
        auto res = Request("POST", "/api/v1/client/init", json, false);
        if (res.success && appId_.empty()) {
            std::string pub = ExtractString(res.rawJson, "applicationId");
            if (!pub.empty()) appId_ = pub;
        }
        return res;
    }

    SteroidResult CheckVersion() {
        std::string json = "{" + IdentityFields() + "\"version\":\"" + Escape(version_) + "\"}";
        return Request("POST", "/api/v1/client/version/check", json, false);
    }

    SteroidResult Login(const std::string& username, const std::string& password) {
        std::string json = "{" + IdentityFields() +
                           "\"username\":\"" + Escape(username) + "\"," +
                           "\"password\":\"" + Escape(password) + "\"," +
                           "\"hwid\":\"" + Escape(hwid_) + "\"," +
                           "\"installationId\":\"" + Escape(hwid_) + "\"," +
                           "\"version\":\"" + Escape(version_) + "\"}";
        auto res = Request("POST", "/api/v1/client/login", json, false);
        ApplySession(res);
        return res;
    }

    SteroidResult Register(
        const std::string& username,
        const std::string& password,
        const std::string& email = "",
        const std::string& licenseKey = "") {
        std::string json = "{" + IdentityFields() +
                           "\"username\":\"" + Escape(username) + "\"," +
                           "\"password\":\"" + Escape(password) + "\"";
        if (!email.empty()) json += ",\"email\":\"" + Escape(email) + "\"";
        if (!licenseKey.empty()) json += ",\"licenseKey\":\"" + Escape(licenseKey) + "\"";
        json += ",\"hwid\":\"" + Escape(hwid_) + "\"," +
                "\"installationId\":\"" + Escape(hwid_) + "\"," +
                "\"version\":\"" + Escape(version_) + "\"}";
        auto res = Request("POST", "/api/v1/client/register", json, false);
        ApplySession(res);
        return res;
    }

    SteroidResult ActivateLicense(const std::string& licenseKey, const std::string& username = "") {
        std::string json = "{" + IdentityFields() +
                           "\"licenseKey\":\"" + Escape(licenseKey) + "\"," +
                           "\"hwid\":\"" + Escape(hwid_) + "\"," +
                           "\"installationId\":\"" + Escape(hwid_) + "\"," +
                           "\"version\":\"" + Escape(version_) + "\"";
        if (!username.empty()) json += ",\"username\":\"" + Escape(username) + "\"";
        json += "}";
        auto res = Request("POST", "/api/v1/client/license/activate", json, false);
        ApplySession(res);
        return res;
    }

    SteroidResult UpgradeLicense(const std::string& username, const std::string& licenseKey) {
        std::string json = "{" + IdentityFields() +
                           "\"username\":\"" + Escape(username) + "\"," +
                           "\"licenseKey\":\"" + Escape(licenseKey) + "\"," +
                           "\"hwid\":\"" + Escape(hwid_) + "\"," +
                           "\"installationId\":\"" + Escape(hwid_) + "\"}";
        return Request("POST", "/api/v1/client/license/upgrade", json, false);
    }

    SteroidResult ValidateLicense(const std::string& licenseKey) {
        std::string json = "{" + IdentityFields() +
                           "\"licenseKey\":\"" + Escape(licenseKey) + "\"," +
                           "\"hwid\":\"" + Escape(hwid_) + "\"," +
                           "\"installationId\":\"" + Escape(hwid_) + "\"}";
        return Request("POST", "/api/v1/client/license/validate", json, false);
    }

    SteroidResult CheckSession() {
        auto res = Request("POST", "/api/v1/client/session/check", "{}", true);
        if (res.success) PopulateUser(res);
        return res;
    }

    SteroidResult RefreshSession() {
        std::string json = "{" + IdentityFields() + "\"refreshToken\":\"" + Escape(refreshToken_) + "\"}";
        auto res = Request("POST", "/api/v1/client/session/refresh", json, true);
        ApplySession(res);
        return res;
    }

    SteroidResult GetSubscriptions() {
        return Request("POST", "/api/v1/client/subscription/validate", "{}", true);
    }

    std::string GetVariable(const std::string& key) {
        std::string json = "{" + IdentityFields() + "\"key\":\"" + Escape(key) + "\"}";
        auto res = Request("POST", "/api/v1/client/variables/get", json, !accessToken_.empty());
        if (!res.success) return "";
        return ExtractString(res.rawJson, "value");
    }

    SteroidResult ListFiles() {
        return Request("GET", "/api/v1/client/files", "", true);
    }

    SteroidResult Logout() {
        auto res = Request("POST", "/api/v1/client/logout", "{}", true);
        accessToken_.clear();
        refreshToken_.clear();
        currentUser_ = UserInfo{};
        return res;
    }

    static std::string GetSystemHwid() {
#ifdef _WIN32
        HKEY hKey = nullptr;
        if (RegOpenKeyExA(HKEY_LOCAL_MACHINE, "SOFTWARE\\Microsoft\\Cryptography", 0, KEY_READ | KEY_WOW64_64KEY, &hKey) == ERROR_SUCCESS) {
            char buf[128]{};
            DWORD size = sizeof(buf);
            DWORD type = 0;
            if (RegQueryValueExA(hKey, "MachineGuid", nullptr, &type, reinterpret_cast<LPBYTE>(buf), &size) == ERROR_SUCCESS) {
                RegCloseKey(hKey);
                if (buf[0] != '\0') return std::string("hwid_") + buf;
            }
            RegCloseKey(hKey);
        }
        char comp[MAX_COMPUTERNAME_LENGTH + 1]{};
        DWORD len = MAX_COMPUTERNAME_LENGTH + 1;
        if (GetComputerNameA(comp, &len)) return std::string("hwid_") + comp;
#endif
        return "hwid_cpp_default_device";
    }

private:
    std::string appId_;
    std::string name_;
    std::string ownerId_;
    std::string secret_;
    std::string version_;
    std::string baseUrl_;
    std::string hwid_;
    std::string accessToken_;
    std::string refreshToken_;
    UserInfo currentUser_;

    static std::string TrimTrailingSlash(std::string s) {
        while (!s.empty() && s.back() == '/') s.pop_back();
        return s;
    }

    std::string IdentityFields() const {
        std::string f;
        if (!appId_.empty()) f += "\"applicationId\":\"" + Escape(appId_) + "\",";
        if (!name_.empty()) f += "\"name\":\"" + Escape(name_) + "\",";
        if (!ownerId_.empty()) f += "\"ownerId\":\"" + Escape(ownerId_) + "\",";
        if (!secret_.empty()) f += "\"secret\":\"" + Escape(secret_) + "\",";
        return f;
    }

    static std::string Escape(const std::string& s) {
        std::ostringstream o;
        for (unsigned char c : s) {
            switch (c) {
                case '"': o << "\\\""; break;
                case '\\': o << "\\\\"; break;
                case '\b': o << "\\b"; break;
                case '\f': o << "\\f"; break;
                case '\n': o << "\\n"; break;
                case '\r': o << "\\r"; break;
                case '\t': o << "\\t"; break;
                default: o << c; break;
            }
        }
        return o.str();
    }

    static std::string ExtractString(const std::string& json, const std::string& key) {
        std::string needle = "\"" + key + "\":\"";
        auto pos = json.find(needle);
        if (pos == std::string::npos) return "";
        pos += needle.size();
        std::string out;
        for (size_t i = pos; i < json.size(); ++i) {
            if (json[i] == '\\' && i + 1 < json.size()) {
                out.push_back(json[++i]);
            } else if (json[i] == '"') {
                break;
            } else {
                out.push_back(json[i]);
            }
        }
        return out;
    }

    static int ExtractInt(const std::string& json, const std::string& key, int fallback = 0) {
        std::string needle = "\"" + key + "\":";
        auto pos = json.find(needle);
        if (pos == std::string::npos) return fallback;
        pos += needle.size();
        try {
            return std::stoi(json.substr(pos));
        } catch (...) {
            return fallback;
        }
    }

    void PopulateUser(SteroidResult& res) {
        res.user.id = ExtractString(res.rawJson, "id");
        res.user.username = ExtractString(res.rawJson, "username");
        res.user.email = ExtractString(res.rawJson, "email");
        res.user.subscriptionTier = ExtractString(res.rawJson, "subscriptionTier");
        res.user.subscriptionLevel = ExtractInt(res.rawJson, "subscriptionLevel", 1);
        res.user.expiresAt = ExtractString(res.rawJson, "expiresAt");
        res.user.hwid = ExtractString(res.rawJson, "hwid");
        res.user.isLifetime = res.rawJson.find("\"isLifetime\":true") != std::string::npos;
        res.user.hwidLock = res.rawJson.find("\"hwidLock\":false") == std::string::npos;
        currentUser_ = res.user;
    }

    void ApplySession(SteroidResult& res) {
        if (!res.success) return;
        std::string acc = ExtractString(res.rawJson, "accessToken");
        std::string ref = ExtractString(res.rawJson, "refreshToken");
        if (!acc.empty()) accessToken_ = acc;
        if (!ref.empty()) refreshToken_ = ref;
        PopulateUser(res);
    }

    SteroidResult Request(const std::string& method, const std::string& path, const std::string& body, bool useAuth) {
        SteroidResult out;
#ifdef _WIN32
        bool isHttps = baseUrl_.rfind("https://", 0) == 0;
        std::string hostPort = isHttps ? baseUrl_.substr(8) : (baseUrl_.rfind("http://", 0) == 0 ? baseUrl_.substr(7) : baseUrl_);
        auto slash = hostPort.find('/');
        if (slash != std::string::npos) hostPort = hostPort.substr(0, slash);

        std::string host = hostPort;
        INTERNET_PORT port = isHttps ? INTERNET_DEFAULT_HTTPS_PORT : INTERNET_DEFAULT_HTTP_PORT;
        auto colon = hostPort.find(':');
        if (colon != std::string::npos) {
            host = hostPort.substr(0, colon);
            port = static_cast<INTERNET_PORT>(std::stoi(hostPort.substr(colon + 1)));
        }

        std::wstring wHost(host.begin(), host.end());
        std::wstring wMethod(method.begin(), method.end());
        std::wstring wPath(path.begin(), path.end());
        HINTERNET hSession = WinHttpOpen(L"SteroidAuth-CppSDK/1.0", WINHTTP_ACCESS_TYPE_DEFAULT_PROXY, WINHTTP_NO_PROXY_NAME, WINHTTP_NO_PROXY_BYPASS, 0);
        if (!hSession) { out.message = "WinHttpOpen failed"; return out; }

        HINTERNET hConnect = WinHttpConnect(hSession, wHost.c_str(), port, 0);
        HINTERNET hRequest = hConnect ? WinHttpOpenRequest(hConnect, wMethod.c_str(), wPath.c_str(), nullptr, WINHTTP_NO_REFERER, WINHTTP_DEFAULT_ACCEPT_TYPES, isHttps ? WINHTTP_FLAG_SECURE : 0) : nullptr;
        if (hRequest) {
            std::wstring headers = L"Content-Type: application/json\r\n";
            if (useAuth && !accessToken_.empty()) {
                std::wstring wTok(accessToken_.begin(), accessToken_.end());
                headers += L"Authorization: Bearer " + wTok + L"\r\n";
            }
            BOOL sent = WinHttpSendRequest(
                hRequest,
                headers.c_str(),
                static_cast<DWORD>(headers.size()),
                body.empty() ? WINHTTP_NO_REQUEST_DATA : const_cast<char*>(body.data()),
                static_cast<DWORD>(body.size()),
                static_cast<DWORD>(body.size()),
                0);
            if (sent && WinHttpReceiveResponse(hRequest, nullptr)) {
                DWORD avail = 0;
                std::string resp;
                while (WinHttpQueryDataAvailable(hRequest, &avail) && avail > 0) {
                    std::vector<char> buf(avail);
                    DWORD read = 0;
                    if (WinHttpReadData(hRequest, buf.data(), avail, &read)) resp.append(buf.data(), read);
                }
                out.rawJson = resp;
                out.success = resp.find("\"success\":true") != std::string::npos;
                out.message = ExtractString(resp, "message");
                out.errorCode = ExtractString(resp, "errorCode");
                out.requestId = ExtractString(resp, "requestId");
            } else {
                out.message = "HTTP request failed";
            }
            WinHttpCloseHandle(hRequest);
        }
        if (hConnect) WinHttpCloseHandle(hConnect);
        WinHttpCloseHandle(hSession);
#else
        (void)method; (void)path; (void)body; (void)useAuth;
        out.message = "WinHTTP backend compiled for Windows. On Linux/macOS, link libcurl.";
#endif
        return out;
    }
};

} // namespace steroid
