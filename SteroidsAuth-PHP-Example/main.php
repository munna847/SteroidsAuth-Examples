<?php
require_once __DIR__ . '/SteroidAuthClient.php';

echo "=== Steroid Auth — Official PHP Example (https://steroidsauth.pages.dev) ===\n";
$appId = getenv('STEROID_APP_ID') ?: readline("Public Application ID (app_...): ");
$client = new SteroidAuthClient($appId, '1.0.0', 'https://steroidsauth.pages.dev');

$init = $client->initialize();
print_r($init);
if (!empty($init['success'])) {
    $opt = readline("1. Login | 2. Register | 3. License Only: ");
    if ($opt === '1') {
        $res = $client->login(readline("Username: "), readline("Password: "));
    } elseif ($opt === '2') {
        $res = $client->register(readline("Username: "), readline("Password: "), null, readline("License (optional): ") ?: null);
    } else {
        $res = $client->activateLicense(readline("License Key: "));
    }
    print_r($res);
    if (!empty($res['success'])) {
        print_r($client->checkSession());
        $client->logout();
    }
}
