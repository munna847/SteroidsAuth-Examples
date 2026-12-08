<?php

declare(strict_types=1);

class SteroidAuthClient
{
    private string $applicationId;
    private string $name;
    private string $ownerId;
    private string $secret;
    private string $version;
    private string $baseUrl;
    private string $hwid;
    private ?string $accessToken = null;

    public function __construct(
        string $applicationIdOrName,
        string $versionOrOwnerId,
        string $baseUrlOrSecret = 'https://steroidsauth.pages.dev',
        ?string $versionIfSecret = null,
        string $baseUrl = 'https://steroidsauth.pages.dev',
        ?string $hwid = null
    ) {
        if ($versionIfSecret !== null) {
            $this->applicationId = '';
            $this->name = trim($applicationIdOrName);
            $this->ownerId = trim($versionOrOwnerId);
            $this->secret = trim($baseUrlOrSecret);
            $this->version = trim($versionIfSecret);
            $this->baseUrl = rtrim($baseUrl, '/');
        } else {
            $this->applicationId = trim($applicationIdOrName);
            $this->name = '';
            $this->ownerId = '';
            $this->secret = '';
            $this->version = trim($versionOrOwnerId);
            $this->baseUrl = rtrim($baseUrlOrSecret, '/');
        }
        $this->hwid = $hwid ?? ('hwid_' . bin2hex(random_bytes(12)));
    }

    private function identity(): array
    {
        $id = [];
        if ($this->applicationId !== '') $id['applicationId'] = $this->applicationId;
        if ($this->name !== '') $id['name'] = $this->name;
        if ($this->ownerId !== '') $id['ownerId'] = $this->ownerId;
        if ($this->secret !== '') $id['secret'] = $this->secret;
        return $id;
    }

    public function initialize(): array
    {
        return $this->post('/api/v1/client/init', array_merge($this->identity(), ['version' => $this->version]));
    }

    public function login(string $username, string $password): array
    {
        $res = $this->post('/api/v1/client/login', array_merge($this->identity(), [
            'username' => $username, 'password' => $password, 'hwid' => $this->hwid, 'installationId' => $this->hwid, 'version' => $this->version,
        ]));
        $this->captureSession($res);
        return $res;
    }

    public function register(string $username, string $password, ?string $email = null, ?string $licenseKey = null): array
    {
        $res = $this->post('/api/v1/client/register', array_merge($this->identity(), [
            'username' => $username, 'password' => $password, 'email' => $email, 'licenseKey' => $licenseKey, 'hwid' => $this->hwid, 'installationId' => $this->hwid, 'version' => $this->version,
        ]));
        $this->captureSession($res);
        return $res;
    }

    public function activateLicense(string $licenseKey, ?string $username = null): array
    {
        $res = $this->post('/api/v1/client/license/activate', array_merge($this->identity(), [
            'licenseKey' => $licenseKey, 'username' => $username, 'hwid' => $this->hwid, 'installationId' => $this->hwid, 'version' => $this->version,
        ]));
        $this->captureSession($res);
        return $res;
    }

    public function upgradeLicense(string $username, string $licenseKey): array
    {
        return $this->post('/api/v1/client/license/upgrade', array_merge($this->identity(), [
            'username' => $username, 'licenseKey' => $licenseKey,
        ]));
    }

    public function checkSession(): array { return $this->post('/api/v1/client/session/check', [], true); }
    public function getSubscriptions(): array { return $this->post('/api/v1/client/subscription/validate', [], true); }
    public function getVariable(string $key): array
    {
        return $this->post('/api/v1/client/variables/get', array_merge($this->identity(), ['key' => $key]), $this->accessToken !== null);
    }

    public function logout(): array
    {
        $res = $this->post('/api/v1/client/logout', [], true);
        $this->accessToken = null;
        return $res;
    }

    private function captureSession(array $res): void
    {
        if (!empty($res['success']) && !empty($res['data']['accessToken'])) {
            $this->accessToken = $res['data']['accessToken'];
        }
    }

    private function post(string $path, array $body, bool $auth = false): array
    {
        $ch = curl_init($this->baseUrl . $path);
        $headers = ['Content-Type: application/json', 'User-Agent: SteroidAuth-PHPSDK/1.0'];
        if ($auth && $this->accessToken) $headers[] = 'Authorization: Bearer ' . $this->accessToken;
        curl_setopt_array($ch, [
            CURLOPT_RETURNTRANSFER => true,
            CURLOPT_POST => true,
            CURLOPT_HTTPHEADER => $headers,
            CURLOPT_POSTFIELDS => json_encode($body),
            CURLOPT_TIMEOUT => 20,
        ]);
        $raw = curl_exec($ch);
        curl_close($ch);
        return json_decode($raw ?: '{}', true) ?: ['success' => false, 'message' => 'HTTP error'];
    }
}
