package main

import (
	"bufio"
	"context"
	"fmt"
	"os"
	"strings"

	steroidauth "github.com/steroidsauth/steroidsauth-go-example"
)

func main() {
	r := bufio.NewReader(os.Stdin)
	ask := func(env, label, def string) string {
		if v := strings.TrimSpace(os.Getenv(env)); v != "" { return v }
		if def != "" { fmt.Printf("%s [%s]: ", label, def) } else { fmt.Printf("%s: ", label) }
		line, _ := r.ReadString('\n')
		line = strings.TrimSpace(line)
		if line == "" { return def }
		return line
	}

	fmt.Println("================================================")
	fmt.Println("   Steroid Auth — Official Go Client            ")
	fmt.Println("   Endpoint: https://steroidsauth.pages.dev     ")
	fmt.Println("================================================")

	baseURL := ask("STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev")
	name := ask("STEROID_APP_NAME", "App Name (leave blank for Public App ID)", "")
	var client *steroidauth.Client
	if name != "" {
		client = steroidauth.NewClientWithSecret(name, ask("STEROID_OWNER_ID", "Owner ID", ""), ask("STEROID_APP_SECRET", "Secret", ""), "1.0.0", baseURL)
	} else {
		client = steroidauth.NewClient(ask("STEROID_APP_ID", "Public App ID (app_...)", ""), "1.0.0", baseURL)
	}

	ctx := context.Background()
	initRes, err := client.Initialize(ctx)
	if err != nil || !initRes.Success {
		fmt.Println("[!] Init failed:", err, initRes)
		return
	}
	fmt.Printf("[+] Connected (HWID: %s)\n", client.HWID)

	for {
		fmt.Println("\n[1] Login | [2] Register | [3] License Only | [4] Upgrade | [0] Exit")
		opt := ask("STEROID_OPT", "Option", "3")
		var res *steroidauth.Response
		switch opt {
		case "1":
			res, _ = client.Login(ctx, ask("STEROID_USERNAME", "Username", ""), ask("STEROID_PASSWORD", "Password", ""))
		case "2":
			res, _ = client.Register(ctx, ask("STEROID_USERNAME", "Username", ""), ask("STEROID_PASSWORD", "Password", ""), ask("STEROID_EMAIL", "Email", ""), ask("STEROID_LICENSE_KEY", "License", ""))
		case "3":
			res, _ = client.ActivateLicense(ctx, ask("STEROID_LICENSE_KEY", "License Key", ""), "")
		case "4":
			upg, _ := client.UpgradeLicense(ctx, ask("STEROID_USERNAME", "Username", ""), ask("STEROID_LICENSE_KEY", "License Key", ""))
			fmt.Println("Upgrade:", upg.Success, upg.Message)
			continue
		case "0":
			return
		default:
			continue
		}

		if res != nil && res.Success {
			fmt.Println("[+] Authenticated!", res.Data)
			for {
				fmt.Println("\n[1] Check Session | [2] Subscriptions | [3] Fetch Variable | [0] Logout & Exit")
				act := ask("STEROID_ACT", "Choice", "0")
				if act == "1" {
					s, _ := client.CheckSession(ctx)
					fmt.Println("Session:", s.Success, s.Message)
				} else if act == "2" {
					sub, _ := client.GetSubscriptions(ctx)
					fmt.Println("Subscription:", sub.Data)
				} else if act == "3" {
					v, _ := client.GetVariable(ctx, ask("STEROID_VAR", "Variable Key", "WELCOME_MSG"))
					fmt.Println("Variable:", v.Data)
				} else {
					_, _ = client.Logout(ctx)
					fmt.Println("[+] Logged out cleanly.")
					return
				}
			}
		}
		fmt.Println("[!] Denied:", res.Message)
	}
}
