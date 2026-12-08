using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SdkClient = SteroidAuth.SteroidAuthClient;
using SteroidAuth;

namespace SteroidAuthClient;

public partial class MainWindow : Window
{
    private SdkClient? _client;

    public MainWindow()
    {
        InitializeComponent();
        AppIdBox.Text = Environment.GetEnvironmentVariable("STEROID_APP_ID") ?? "";
        var apiEnv = Environment.GetEnvironmentVariable("STEROID_API_URL");
        if (!string.IsNullOrWhiteSpace(apiEnv)) ApiUrlBox.Text = apiEnv;

        Loaded += (_, _) =>
        {
            ((Storyboard)Resources["AmbientGlowAnim"]).Begin();
            ((Storyboard)Resources["SpinnerAnim"]).Begin();
            HighlightTab(TabLicenseBtn);
        };
    }

    private void Header_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void SwitchMode_License(object sender, RoutedEventArgs e) => SetMode(LicenseFields, TabLicenseBtn);
    private void SwitchMode_Login(object sender, RoutedEventArgs e) => SetMode(LoginFields, TabLoginBtn);
    private void SwitchMode_Register(object sender, RoutedEventArgs e) => SetMode(RegisterFields, TabRegBtn);

    private void SetMode(StackPanel target, Button activeTab)
    {
        LicenseFields.Visibility = Visibility.Collapsed;
        LoginFields.Visibility = Visibility.Collapsed;
        RegisterFields.Visibility = Visibility.Collapsed;
        target.Visibility = Visibility.Visible;
        AnimateIn(target);
        HighlightTab(activeTab);
    }

    private void HighlightTab(Button active)
    {
        foreach (var btn in new[] { TabLicenseBtn, TabLoginBtn, TabRegBtn })
        {
            btn.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(btn == active ? "#FF4D6D" : "#2A1219"));
            btn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(btn == active ? "#FFFFFF" : "#94A3B8"));
        }
    }

    private async Task<SdkClient?> EnsureInitializedClientAsync()
    {
        var appId = AppIdBox.Text.Trim();
        var baseUrl = ApiUrlBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(appId))
        {
            ShowToast("Enter your Public Application ID first.", isError: true);
            return null;
        }

        _client?.Dispose();
        _client = new SdkClient(appId, "1.0.0", baseUrl);
        var init = await _client.InitializeAsync();
        if (!init.Success)
        {
            ShowToast($"Init failed: {init.Message}", isError: true);
            return null;
        }
        return _client;
    }

    private async void ActivateLicense_Click(object sender, RoutedEventArgs e)
    {
        SetBusy(true);
        try
        {
            var client = await EnsureInitializedClientAsync();
            if (client is null) return;

            var res = await client.ActivateLicenseAsync(LicenseKeyBox.Text.Trim());
            await HandleAuthResultAsync(res);
        }
        catch (Exception ex) { ShowToast(ex.Message, isError: true); }
        finally { SetBusy(false); }
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        SetBusy(true);
        try
        {
            var client = await EnsureInitializedClientAsync();
            if (client is null) return;

            var res = await client.LoginAsync(LoginUserBox.Text.Trim(), LoginPassBox.Password);
            await HandleAuthResultAsync(res);
        }
        catch (Exception ex) { ShowToast(ex.Message, isError: true); }
        finally { SetBusy(false); }
    }

    private async void Register_Click(object sender, RoutedEventArgs e)
    {
        SetBusy(true);
        try
        {
            var client = await EnsureInitializedClientAsync();
            if (client is null) return;

            var lic = string.IsNullOrWhiteSpace(RegLicBox.Text) ? null : RegLicBox.Text.Trim();
            var email = string.IsNullOrWhiteSpace(RegEmailBox.Text) ? null : RegEmailBox.Text.Trim();
            var res = await client.RegisterAsync(RegUserBox.Text.Trim(), RegPassBox.Password, email, lic);
            await HandleAuthResultAsync(res);
        }
        catch (Exception ex) { ShowToast(ex.Message, isError: true); }
        finally { SetBusy(false); }
    }

    private async Task HandleAuthResultAsync(SteroidResponse<AuthSessionData> res)
    {
        if (!res.Success || res.Data?.User is null)
        {
            ShowToast(res.Message, isError: true);
            return;
        }

        var sub = await _client!.GetSubscriptionsAsync();
        DashUsername.Text = res.Data.User.Username;
        DashTier.Text = $"{sub.Data?.TierName ?? res.Data.User.SubscriptionTier} (Level {sub.Data?.Level ?? res.Data.User.SubscriptionLevel})";
        DashExpiry.Text = res.Data.User.IsLifetime
            ? "Lifetime Access"
            : res.Data.User.SubscriptionExpiresAt?.LocalDateTime.ToString("g") ?? "Active";
        DashSessionStatus.Text = "Active â€¢ Verified";
        DashSessionStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#34D399"));

        AuthPanel.Visibility = Visibility.Collapsed;
        UserDashboardPanel.Visibility = Visibility.Visible;
        AnimateIn(UserDashboardPanel);
        ShowToast("Authentication succeeded.", isError: false);
    }

    private async void VerifySession_Click(object sender, RoutedEventArgs e)
    {
        if (_client is null) return;
        var res = await _client.CheckSessionAsync();
        if (res.Success)
        {
            DashSessionStatus.Text = $"Verified at {DateTime.Now:T}";
            DashSessionStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#34D399"));
            ShowToast("Session active and valid.", isError: false);
        }
        else
        {
            DashSessionStatus.Text = $"Invalid: {res.Message}";
            DashSessionStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F87171"));
            ShowToast(res.Message, isError: true);
        }
    }

    private async void Logout_Click(object sender, RoutedEventArgs e)
    {
        if (_client is not null)
        {
            await _client.LogoutAsync();
            _client.Dispose();
            _client = null;
        }
        UserDashboardPanel.Visibility = Visibility.Collapsed;
        AuthPanel.Visibility = Visibility.Visible;
        AnimateIn(AuthPanel);
        ShowToast("Signed out cleanly.", isError: false);
    }

    private void SetBusy(bool busy) => LoadingPanel.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;

    private void ShowToast(string msg, bool isError)
    {
        ToastBanner.Visibility = Visibility.Visible;
        ToastBanner.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isError ? "#EF4444" : "#FF1E38"));
        ToastText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isError ? "#FCA5A5" : "#FF4D6D"));
        ToastText.Text = msg;
    }

    private static void AnimateIn(UIElement element)
    {
        var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
        element.BeginAnimation(OpacityProperty, anim);
    }
}

