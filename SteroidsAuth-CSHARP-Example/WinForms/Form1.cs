using System.Drawing;
using System.Windows.Forms;
using SteroidAuth;

namespace SteroidWinForms;

public sealed class Form1 : Form
{
    private readonly TextBox _appIdBox = new() { PlaceholderText = "Public Application ID (app_...)", Left = 24, Top = 22, Width = 350 };
    private readonly TextBox _userBox = new() { PlaceholderText = "Username (for Login / Register)", Left = 24, Top = 60, Width = 170 };
    private readonly TextBox _passBox = new() { PlaceholderText = "Password", UseSystemPasswordChar = true, Left = 204, Top = 60, Width = 170 };
    private readonly TextBox _licenseBox = new() { PlaceholderText = "License Key (STRD-...)", Left = 24, Top = 98, Width = 350 };
    private readonly Button _licenseBtn = new() { Text = "Activate License", Left = 24, Top = 138, Width = 112, Height = 36 };
    private readonly Button _loginBtn = new() { Text = "Login", Left = 143, Top = 138, Width = 112, Height = 36 };
    private readonly Button _registerBtn = new() { Text = "Register", Left = 262, Top = 138, Width = 112, Height = 36 };
    private readonly Label _status = new() { Left = 24, Top = 186, Width = 350, Height = 100, Text = "Connected endpoint: https://steroidsauth.pages.dev" };

    public Form1()
    {
        Text = "Steroid Auth — WinForms Client";
        Width = 415;
        Height = 340;
        BackColor = Color.FromArgb(5, 3, 4);
        ForeColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        foreach (var tb in new[] { _appIdBox, _userBox, _passBox, _licenseBox })
        {
            tb.BackColor = Color.FromArgb(12, 6, 8);
            tb.ForeColor = Color.White;
            tb.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(tb);
        }

        foreach (var btn in new[] { _licenseBtn, _loginBtn, _registerBtn })
        {
            btn.BackColor = Color.FromArgb(255, 30, 56);
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            Controls.Add(btn);
        }

        _licenseBtn.Click += async (_, _) => await RunAuth("license");
        _loginBtn.Click += async (_, _) => await RunAuth("login");
        _registerBtn.Click += async (_, _) => await RunAuth("register");
        Controls.Add(_status);
    }

    private async Task RunAuth(string mode)
    {
        _licenseBtn.Enabled = _loginBtn.Enabled = _registerBtn.Enabled = false;
        _status.Text = "Connecting to https://steroidsauth.pages.dev...";
        try
        {
            using var client = new SteroidAuthClient(_appIdBox.Text.Trim(), "1.0.0", "https://steroidsauth.pages.dev");
            var init = await client.InitializeAsync();
            if (!init.Success) { _status.Text = $"Init failed: {init.Message}"; return; }

            var res = mode switch
            {
                "login" => await client.LoginAsync(_userBox.Text.Trim(), _passBox.Text),
                "register" => await client.RegisterAsync(_userBox.Text.Trim(), _passBox.Text, null, _licenseBox.Text.Trim()),
                _ => await client.ActivateLicenseAsync(_licenseBox.Text.Trim())
            };

            if (!res.Success) { _status.Text = $"Denied: {res.Message}"; return; }
            var sub = await client.GetSubscriptionsAsync();
            _status.Text = $"Authenticated: {client.CurrentUser?.Username}\nTier: {sub.Data?.TierName}\nExpires: {(sub.Data?.IsLifetime == true ? "Lifetime" : sub.Data?.ExpiresAt?.ToString("g"))}";
        }
        finally
        {
            _licenseBtn.Enabled = _loginBtn.Enabled = _registerBtn.Enabled = true;
        }
    }
}
