<?php
require_once __DIR__ . '/SteroidAuthClient.php';

echo "================================================\n";
echo "   Steroid Auth — Official PHP Client           \n";
echo "   Endpoint: https://steroidsauth.pages.dev     \n";
echo "================================================\n\n";

$baseUrl = getenv('STEROID_API_URL') ?: 'https://steroidsauth.pages.dev';
$name = getenv('STEROID_APP_NAME') ?: readline("App Name (blank for Public App ID): ");
$client = $name !== ''
    ? new SteroidAuthClient($name, readline("Owner ID (own_...): "), readline("App Secret (sec_...): "), '1.0.0', $baseUrl)
    : new SteroidAuthClient(getenv('STEROID_APP_ID') ?: readline("Public App ID (app_...): "), '1.0.0', $baseUrl);

$init = $client->initialize();
if (empty($init['success'])) {
    echo "[!] Init failed: " . ($init['message'] ?? 'Unknown error') . "\n";
    exit(1);
}
echo "[+] Connected to Steroid Auth!\n";

echo "\n[1] Login | [2] Register | [3] License Only | [4] Upgrade\nOption: ";
$opt = trim(fgets(STDIN) ?: '3');
if ($opt === '1') {
    $res = $client->login(readline("Username: "), readline("Password: "));
} elseif ($opt === '2') {
    $res = $client->register(readline("Username: "), readline("Password: "), readline("Email (optional): ") ?: null, readline("License (optional): ") ?: null);
} elseif ($opt === '4') {
    print_r($client->upgradeLicense(readline("Username: "), readline("Upgrade License Key: ")));
    exit(0);
} else {
    $res = $client->activateLicense(readline("License Key: "));
}

print_r($res);
if (!empty($res['success'])) {
    while (true) {
        echo "\n[1] Session | [2] Subscription | [3] Variable | [0] Logout & Exit: ";
        $act = trim(fgets(STDIN) ?: '0');
        if ($act === '1') print_r($client->checkSession());
        elseif ($act === '2') print_r($client->getSubscriptions());
        elseif ($act === '3') print_r($client->getVariable(readline("Variable Key: ")));
        else { $client->logout(); echo "[+] Logged out cleanly.\n"; break; }
    }
}
