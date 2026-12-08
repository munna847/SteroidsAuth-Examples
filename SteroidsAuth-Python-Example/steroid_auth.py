from __future__ import annotations

import hashlib
import json
import os
import platform
import urllib.error
import urllib.request
import uuid
from dataclasses import dataclass
from pathlib import Path
from typing import Any, Dict, Optional


@dataclass
class SteroidResponse:
    success: bool
    message: str
    error_code: Optional[str] = None
    request_id: str = ""
    data: Optional[Dict[str, Any]] = None


class SteroidAuthClient:
    """Official zero-dependency Python SDK for Steroid Auth (https://steroidsauth.pages.dev)."""

    def __init__(
        self,
        name: str = "",
        owner_id: str = "",
        secret: str = "",
        version: str = "1.0.0",
        application_id: str = "",
        base_url: str = "https://steroidsauth.pages.dev",
        timeout: float = 15.0,
        hwid: Optional[str] = None,
    ) -> None:
        self.application_id = application_id.strip()
        self.name = name.strip()
        self.owner_id = owner_id.strip()
        self.secret = secret.strip()
        self.version = version.strip()
        self.base_url = base_url.rstrip("/")
        self.timeout = timeout
        self.hwid = hwid or self._get_system_hwid()
        self.access_token: Optional[str] = None
        self.refresh_token: Optional[str] = None
        self.current_user: Optional[Dict[str, Any]] = None
        self.public_variables: Dict[str, str] = {}

    def _identity(self) -> Dict[str, Any]:
        payload: Dict[str, Any] = {}
        if self.application_id:
            payload["applicationId"] = self.application_id
        if self.name:
            payload["name"] = self.name
        if self.owner_id:
            payload["ownerId"] = self.owner_id
        if self.secret:
            payload["secret"] = self.secret
        return payload

    def initialize(self) -> SteroidResponse:
        res = self._request("POST", "/api/v1/client/init", {**self._identity(), "version": self.version})
        if res.success and res.data:
            if res.data.get("applicationId"):
                self.application_id = str(res.data["applicationId"])
            self.public_variables = res.data.get("publicVariables") or {}
        return res

    def login(self, username: str, password: str) -> SteroidResponse:
        res = self._request("POST", "/api/v1/client/login", {
            **self._identity(),
            "username": username,
            "password": password,
            "hwid": self.hwid,
            "installationId": self.hwid,
            "version": self.version,
        })
        self._apply_session(res)
        return res

    def register(
        self,
        username: str,
        password: str,
        email: Optional[str] = None,
        license_key: Optional[str] = None,
    ) -> SteroidResponse:
        res = self._request("POST", "/api/v1/client/register", {
            **self._identity(),
            "username": username,
            "password": password,
            "email": email,
            "licenseKey": license_key,
            "hwid": self.hwid,
            "installationId": self.hwid,
            "version": self.version,
        })
        self._apply_session(res)
        return res

    def activate_license(self, license_key: str, username: Optional[str] = None) -> SteroidResponse:
        res = self._request("POST", "/api/v1/client/license/activate", {
            **self._identity(),
            "licenseKey": license_key,
            "username": username,
            "hwid": self.hwid,
            "installationId": self.hwid,
            "version": self.version,
        })
        self._apply_session(res)
        return res

    def upgrade_license(self, username: str, license_key: str) -> SteroidResponse:
        return self._request("POST", "/api/v1/client/license/upgrade", {
            **self._identity(),
            "username": username,
            "licenseKey": license_key,
            "hwid": self.hwid,
            "installationId": self.hwid,
        })

    def validate_license(self, license_key: str) -> SteroidResponse:
        return self._request("POST", "/api/v1/client/license/validate", {
            **self._identity(),
            "licenseKey": license_key,
            "hwid": self.hwid,
        })

    def check_session(self) -> SteroidResponse:
        res = self._request("POST", "/api/v1/client/session/check", {}, auth=True)
        if res.success and res.data and res.data.get("user"):
            self.current_user = res.data["user"]
        return res

    def get_subscriptions(self) -> SteroidResponse:
        return self._request("POST", "/api/v1/client/subscription/validate", {}, auth=True)

    def get_variable(self, key: str) -> SteroidResponse:
        return self._request("POST", "/api/v1/client/variables/get", {**self._identity(), "key": key}, auth=bool(self.access_token))

    def list_files(self) -> SteroidResponse:
        return self._request("GET", "/api/v1/client/files", None, auth=True)

    def logout(self) -> SteroidResponse:
        res = self._request("POST", "/api/v1/client/logout", {}, auth=True)
        self.access_token = None
        self.refresh_token = None
        self.current_user = None
        return res

    def _apply_session(self, res: SteroidResponse) -> None:
        if res.success and res.data:
            self.access_token = res.data.get("accessToken")
            self.refresh_token = res.data.get("refreshToken")
            self.current_user = res.data.get("user")

    def _request(self, method: str, path: str, payload: Optional[Dict[str, Any]], auth: bool = False) -> SteroidResponse:
        body = json.dumps(payload).encode("utf-8") if payload is not None else None
        req = urllib.request.Request(f"{self.base_url}{path}", data=body, method=method)
        req.add_header("User-Agent", "SteroidAuth-PythonSDK/1.0")
        req.add_header("Content-Type", "application/json")
        if auth and self.access_token:
            req.add_header("Authorization", f"Bearer {self.access_token}")
        try:
            with urllib.request.urlopen(req, timeout=self.timeout) as resp:
                raw = resp.read().decode("utf-8")
        except urllib.error.HTTPError as e:
            raw = e.read().decode("utf-8", errors="replace")
        except Exception as exc:
            return SteroidResponse(False, str(exc), "NETWORK_ERROR")

        parsed = json.loads(raw)
        return SteroidResponse(
            success=bool(parsed.get("success")),
            message=str(parsed.get("message", "")),
            error_code=parsed.get("errorCode"),
            request_id=str(parsed.get("requestId", "")),
            data=parsed.get("data"),
        )

    def _get_system_hwid(self) -> str:
        if platform.system() == "Windows":
            try:
                import winreg  # type: ignore
                with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\Microsoft\Cryptography") as k:
                    guid, _ = winreg.QueryValueEx(k, "MachineGuid")
                    raw = f"steroid:{guid}:{platform.node()}".encode("utf-8")
                    return "hwid_" + hashlib.sha256(raw).hexdigest()[:24]
            except Exception:
                pass
        store = Path.home() / ".steroid_auth"
        store.mkdir(parents=True, exist_ok=True)
        key = (self.application_id or f"{self.owner_id}_{self.name}" or "default")[:16].replace("/", "_")
        id_file = store / f"install_{key}.id"
        if id_file.exists():
            val = id_file.read_text(encoding="utf-8").strip()
            if val:
                return val
        val = "hwid_" + uuid.uuid4().hex[:24]
        id_file.write_text(val, encoding="utf-8")
        return val
