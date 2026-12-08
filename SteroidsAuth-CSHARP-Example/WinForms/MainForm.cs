using System.Drawing;
using System.Windows.Forms;
using SteroidAuth;

namespace SteroidWinForms;

public sealed class MainForm : Form
{
    private readonly SteroidAuthClient _client;
    private readonly Label _infoLabel = new() { Left = 24, Top = 20, Width = 380, Height = 100 };
    private readonly TextBox _varKeyBox = new() { PlaceholderText = "Variable Key (e.g. WELCOME_MSG)", Left = 24, Top = 132, Width = 250 };
    private readonly Button _fetchVarBtn = new() { Text = "Fetch Variable", Left = 282, Top = 130, Width = 122, Height = 26 };
    private readonly Button _checkSessBtn = new() { Text = "Verify Session", Left = 24, Top = 172, Width = 120, Height = 34 };
    private readonly Button _filesBtn = new() { Text = "List Cloud Files", Left = 152, Top = 172, Width = 125, Height = 34 };
    private readonly Button _logoutBtn = new() { Text = "Log Out", Left = 285, Top = 172, Width = 119, Height = 34 };
    private readonly TextBox _outputBox = new() { Left = 24, Top = 218, Width = 380, Height = 110, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };

    public MainForm(SteroidAuthClient authenticatedClient)
    {
        _client = authenticatedClient;
        Text = "Steroid Auth — Authenticated Dashboard";
        Width = 445;
        Height = 385;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(5, 3, 4);
        ForeColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        var u = _client.CurrentUser;
        _infoLabel.Text =
            $"User: {u?.Username}\n" +
            $"Subscription: {u?.SubscriptionTier} (Level {u?.SubscriptionLevel})\n" +
            $"Expires: {(u?.IsLifetime == true ? "Lifetime Access" : u?.ExpiresAt?.ToString("g") ?? "Active")}\n" +
            $"HWID Lock: {u?.HwidLock} ({u?.Hwid ?? _client.Hwid})";

        foreach (var tb in new[] { _varKeyBox, _outputBox })
        {
            tb.BackColor = Color.FromArgb(14, 7, 10);
            tb.ForeColor = Color.White;
            tb.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(tb);
        }

        foreach (var btn in new[] { _fetchVarBtn, _checkSessBtn, _filesBtn })
        {
            btn.BackColor = Color.FromArgb(255, 30, 56);
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            Controls.Add(btn);
        }

        _logoutBtn.BackColor = Color.FromArgb(30, 12, 16);
        _logoutBtn.ForeColor = Color.LightCoral;
        _logoutBtn.FlatStyle = FlatStyle.Flat;
        Controls.Add(_logoutBtn);
        Controls.Add(_infoLabel);

        _fetchVarBtn.Click += async (_, _) =>
        {
            var r = await _client.GetVariableAsync(_varKeyBox.Text.Trim());
            _outputBox.Text = r.Success ? $"{r.Data?.Key} = {r.Data?.Value}" : $"Error: {r.Message}";
        };
        _checkSessBtn.Click += async (_, _) =>
        {
            var r = await _client.CheckSessionAsync();
            _outputBox.Text = r.Success ? $"Session VALID (Expires {r.Data?.ExpiresAt:u})" : $"Invalid: {r.Message}";
        };
        _filesBtn.Click += async (_, _) =>
        {
            var r = await _client.ListFilesAsync();
            if (!r.Success || r.Data is null) { _outputBox.Text = r.Message; return; }
            _outputBox.Text = r.Data.Count == 0 ? "No files attached." : string.Join(Environment.NewLine, r.Data.Select(f => $"{f.FileName} ({f.SizeBytes} bytes)"));
        };
        _logoutBtn.Click += async (_, _) =>
        {
            await _client.LogoutAsync();
            _client.Dispose();
            Close();
        };
    }
}
