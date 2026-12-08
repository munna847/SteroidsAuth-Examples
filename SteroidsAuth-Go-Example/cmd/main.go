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
	ask := func(env, label string) string {
		if v := strings.TrimSpace(os.Getenv(env)); v != "" { return v }
		fmt.Print(label + ": ")
		line, _ := r.ReadString('\n')
		return strings.TrimSpace(line)
	}

	fmt.Println("=== Steroid Auth — Official Go Example (https://steroidsauth.pages.dev) ===")
	appId := ask("STEROID_APP_ID", "Public Application ID (app_...)")
	client := steroidauth.NewClient(appId, "1.0.0", "https://steroidsauth.pages.dev")
	ctx := context.Background()

	initRes, err := client.Initialize(ctx)
	if err != nil || !initRes.Success {
		fmt.Println("Init failed:", err, initRes)
		return
	}
	fmt.Println("Initialized! Select [1] Login | [2] Register | [3] License Only:")
	opt := ask("STEROID_OPT", "Option")

	var res *steroidauth.Response
	switch opt {
	case "1":
		res, _ = client.Login(ctx, ask("STEROID_USERNAME", "Username"), ask("STEROID_PASSWORD", "Password"))
	case "2":
		res, _ = client.Register(ctx, ask("STEROID_USERNAME", "Username"), ask("STEROID_PASSWORD", "Password"), "", ask("STEROID_LICENSE_KEY", "License (optional)"))
	default:
		res, _ = client.ActivateLicense(ctx, ask("STEROID_LICENSE_KEY", "License Key"), "")
	}
	fmt.Println("Auth:", res.Success, res.Message)
	if res.Success {
		sess, _ := client.CheckSession(ctx)
		fmt.Println("Session:", sess.Success, sess.Message)
		_, _ = client.Logout(ctx)
	}
}
