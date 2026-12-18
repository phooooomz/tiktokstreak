using TiktokStreakSaver.Services;
using TiktokStreakSaver.Services.Storage;

namespace TiktokStreakSaver;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class LoginPage : ContentPage
{
    private readonly SessionService _sessionService;
    private readonly SettingsService _settingsService;
    private bool _isLoggedIn;
    private bool _webViewTornDown;
    private bool _completionInProgress;
    private EventHandler? _webViewHandlerChanged;
    private bool _handedOffToSync;
    private IDispatcherTimer? _pollTimer;
    private DateTime _waitStartedUtc;
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(1500);
    private static readonly TimeSpan LoginTimeout = TimeSpan.FromMinutes(5);

    public LoginPage()
    {
        InitializeComponent();
        _sessionService = new SessionService();
        _settingsService = new SettingsService();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _webViewTornDown = false;
        _isLoggedIn = false;
        _completionInProgress = false;
        _handedOffToSync = false;
        LoadTikTok();
        StartPolling();
        await TryCompleteExistingSessionAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        StopPolling();
        TearDownLoginWebView();
    }

    private void LoadTikTok()
    {
        LoadingOverlay.IsVisible = true;

        var desktopUa = AppConstants.DesktopChromeUserAgent;
        _sessionService.SetLoginUserAgent(desktopUa);

        if (TikTokWebViewHelper.TryConfigureWebView(TikTokWebView, desktopUa))
        {
            TikTokWebView.Source = TikTokWebViewHelper.LoginUrl;
            return;
        }

        _webViewHandlerChanged = (_, _) =>
        {
            if (_webViewTornDown ||
                !TikTokWebViewHelper.TryConfigureWebView(TikTokWebView, desktopUa))
                return;

            TikTokWebView.HandlerChanged -= _webViewHandlerChanged;
            _webViewHandlerChanged = null;
            TikTokWebView.Source = TikTokWebViewHelper.LoginUrl;
        };
        TikTokWebView.HandlerChanged += _webViewHandlerChanged;
    }

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        // http(s) navigations are real pages. Custom schemes (snssdk://, intent://)
        // crash or white-screen the Android WebView with ERR_UNKNOWN_URL_SCHEME.
        if (e.Url != null && e.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            return;

        e.Cancel = true;

        const string key = "params_url=";
        var idx = e.Url?.IndexOf(key, StringComparison.Ordinal) ?? -1;
        if (idx < 0 || e.Url == null)
            return;

        var rest = e.Url.Substring(idx + key.Length);
        var amp = rest.IndexOf('&');
        if (amp > 0)
            rest = rest.Substring(0, amp);

        var decoded = Uri.UnescapeDataString(rest);
        if (decoded.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            TikTokWebView.Source = decoded;
    }

    private async Task TryCompleteExistingSessionAsync()
    {
        await Task.Delay(800);
        if (_isLoggedIn || _completionInProgress)
            return;

        if (!TikTokWebViewHelper.HasValidSessionCookie())
            return;

        _isLoggedIn = true;
        await Done();
    }

    private async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (_isLoggedIn || _completionInProgress) return;
        LoadingOverlay.IsVisible = false;

        bool hasSession;
        hasSession = TikTokWebViewHelper.HasValidSessionCookie();

        if (!hasSession)
        {
            SetStatus("กรุณากรอกข้อมูลในหน้าของ TikTok", inProgress: true);
            return;
        }

        _isLoggedIn = true;
        await Done();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (TikTokWebView.CanGoBack)
            TikTokWebView.GoBack();
        else
            await LeaveLoginPageAsync();
    }

    private void OnRefreshClicked(object? sender, EventArgs e)
    {
        LoadingOverlay.IsVisible = true;
        TikTokWebView.Reload();
        StartPolling();
    }

    // ---- status + polling ----

    private void SetStatus(string text, bool inProgress)
    {
        StatusLabel.Text = text;
        StatusSpinner.IsRunning = inProgress;
        StatusSpinner.IsVisible = inProgress;
    }

    private void StartPolling()
    {
        StopPolling();
        _waitStartedUtc = DateTime.UtcNow;
        SetStatus("กำลังรอการเข้าสู่ระบบ...", inProgress: true);

        _pollTimer = Dispatcher.CreateTimer();
        _pollTimer.Interval = PollInterval;
        _pollTimer.Tick += OnPollTick;
        _pollTimer.Start();
    }

    private void StopPolling()
    {
        if (_pollTimer == null)
            return;
        _pollTimer.Stop();
        _pollTimer.Tick -= OnPollTick;
        _pollTimer = null;
    }

    private async void OnPollTick(object? sender, EventArgs e)
    {
        if (_isLoggedIn || _completionInProgress)
        {
            StopPolling();
            return;
        }

        if (TikTokWebViewHelper.HasValidSessionCookie())
        {
            StopPolling();
            _isLoggedIn = true;
            SetStatus("เข้าสู่ระบบสำเร็จ กำลังบันทึกข้อมูล...", inProgress: true);
            await Done();
            return;
        }

        if (DateTime.UtcNow - _waitStartedUtc > LoginTimeout)
        {
            StopPolling();
            SetStatus("หมดเวลารอการเข้าสู่ระบบ กรุณากด โหลดใหม่ แล้วลองอีกครั้ง", inProgress: false);
        }
    }

    private void TearDownLoginWebView()
    {
        if (_webViewTornDown)
            return;
        _webViewTornDown = true;
        if (_webViewHandlerChanged != null)
        {
            TikTokWebView.HandlerChanged -= _webViewHandlerChanged;
            _webViewHandlerChanged = null;
        }
        // The background profile sync tears the WebView down itself when it finishes.
        if (_handedOffToSync)
            return;
        TikTokWebViewHelper.TearDownLoginWebView(TikTokWebView);
    }

    private async Task Done()
    {
        if (_completionInProgress)
            return;
        _completionInProgress = true;

        TikTokWebViewHelper.FlushCookies();

        if (!_sessionService.TrySetSessionValid(true, out var persistError))
        {
            _completionInProgress = false;
            await DisplayAlert("บันทึกการเชื่อมต่อไม่สำเร็จ",
                persistError ?? "เข้าสู่ระบบสำเร็จ แต่บันทึกสถานะการเชื่อมต่อบนอุปกรณ์นี้ไม่ได้", "OK");
            return;
        }

        AppStorageProvider.Current.SetBool(AppConstants.AuthRequiredKey, false);

        if (!_settingsService.IsScheduled())
        {
            var context = Platform.CurrentActivity ?? Android.App.Application.Context;
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
        }

        SessionState.NotifyChanged();

        // Login is confirmed: hand the WebView to the background profile sync and leave now.
        // The sync reads the nickname/avatar and tears the WebView down when it finishes.
        _handedOffToSync = true;
        var webView = TikTokWebView;
        TikTokProfileSync.StartInBackground(webView, _sessionService,
            () => TikTokWebViewHelper.TearDownLoginWebView(webView));

        await LeaveLoginPageAsync();
    }

    private async Task LeaveLoginPageAsync()
    {
        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
        else if (Navigation.ModalStack.Count > 0)
            await Navigation.PopModalAsync();
        else if (Shell.Current != null)
            await Shell.Current.GoToAsync("//DashboardPage");
    }
}
