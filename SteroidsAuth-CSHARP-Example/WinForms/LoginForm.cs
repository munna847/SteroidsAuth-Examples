using System.Drawing;
using System.Windows.Forms;
using SteroidAuth;

namespace SteroidWinForms;

public sealed class LoginForm : Form
{
    private readonly TextBox _appIdBox = new() { PlaceholderText = "Public App ID (app_...) OR leave empty for Secret mode", Left = 24, Top = 22, Width = 360 };
    private readonly TextBox _nameBox = new() { PlaceholderText = "App Name (optional)", Left = 24, Top = 56, Width = 176 };
    private readonly TextBox _ownerBox = new() { PlaceholderText = "Owner ID (own_...)", Left = 208, Top = 56, Width = 176 };
    private readonly TextBox _secretBox = new() { PlaceholderText = "App Secret (sec_...)", UseSystemPasswordChar = true, Left = 24, Top = 90, Width = 360 };
    private readonly TextBox _userBox = new() { PlaceholderText = "Username (Login / Register / Upgrade)", Left = 24, Top = 132, Width = 176 };
    private readonly TextBox _passBox = new() { PlaceholderText = "Password", UseSystemPasswordChar = true, Left = 208, Top = 132, Width = 176 };
    private readonly TextBox _licenseBox = new() { PlaceholderText = "License Key (STRD-...)", Left = 24, Top = 166, Width = 360 };

    private readonly Button _licenseBtn = new() { Text = "License Only", Left = 24, Top = 206, Width = 114, Height = 36 };
    private readonly Button _loginBtn = new() { Text = "Login", Left = 147, Top = 206, Width = 114, Height = 36 };
    private readonly Button _registerBtn = new() { Text = "Register", Left = 270, Top = 206, Width = 114, Height = 36 };
    private readonly Button _upgradeBtn = new() { Text = "Upgrade Existing Account", Left = 24, Top = 248, Width = 360, Height = 32 };
    private readonly Label _status = new() { Left = 24, Top = 290, Width = 360, Height = 50, Text = "Connected to https://steroidsauth.pages.dev" };

    public LoginForm()
    {
        Text = "Steroid Auth — Login & License Portal";
        Width = 424;
        Height = 390;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(5, 3, 4);
        ForeColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        foreach (var tb in new[] { _appIdBox, _nameBox, _ownerBox, _secretBox, _userBox, _passBox, _licenseBox })
        {
            tb.BackColor = Color.FromArgb(14, 7, 10);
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

        _upgradeBtn.BackColor = Color.FromArgb(22, 10, 14);
        _upgradeBtn.ForeColor = Color.FromArgb(255, 77, 109);
        _upgradeBtn.FlatStyle = FlatStyle.Flat;
        Controls.Add(_upgradeBtn);

        _licenseBtn.Click += async (_, _) => await RunAuth("license");
        _loginBtn.Click += async (_, _) => await RunAuth("login");
        _registerBtn.Click += async (_, _) => await RunAuth("register");
        _upgradeBtn.Click += async (_, _) => await RunAuth("upgrade");
        Controls.Add(_status);
    }

    private SteroidAuthClient BuildClient()
    {
        if (!string.IsNullOrWhiteSpace(_nameBox.Text))
            return new SteroidAuthClient(_nameBox.Text.Trim(), _ownerBox.Text.Trim(), _secretBox.Text.Trim(), "1.0.0", "https://steroidsauth.pages.dev");
        return new SteroidAuthClient(_appIdBox.Text.Trim(), "1.0.0", "https://steroidsauth.pages.dev");
    }

    private async Task RunAuth(string mode)
    {
        _licenseBtn.Enabled = _loginBtn.Enabled = _registerBtn.Enabled = _upgradeBtn.Enabled = false;
        _status.Text = "Connecting to Steroid Auth...";
        var client = BuildClient();
        try
        {
            var init = await client.InitializeAsync();
            if (!init.Success) { _status.Text = $"Init failed: {init.Message}"; client.Dispose(); return; }

            if (mode == "upgrade")
            {
                var upg = await client.UpgradeLicenseAsync(_userBox.Text.Trim(), _licenseBox.Text.Trim());
                _status.Text = upg.Success ? $"Upgraded: {upg.Message}" : $"Failed: {upg.Message}";
                client.Dispose();
                return;
            }

            var res = mode switch
            {
                "login" => await client.LoginAsync(_userBox.Text.Trim(), _passBox.Text),
                "register" => await client.RegisterAsync(_userBox.Text.Trim(), _passBox.Text, null, _licenseBox.Text.Trim()),
                _ => await client.ActivateLicenseAsync(_licenseBox.Text.Trim())
            };

            if (!res.Success) { _status.Text = $"Denied: {res.Message}"; client.Dispose(); return; }

            Hide();
            using var dash = new MainForm(client);
            dash.ShowDialog(this);
            _status.Text = "Signed out cleanly.";
            Show();
        }
        finally
        {
            _licenseBtn.Enabled = _loginBtn.Enabled = _registerBtn.Enabled = _upgradeBtn.Enabled = true;
        }
    }
}
