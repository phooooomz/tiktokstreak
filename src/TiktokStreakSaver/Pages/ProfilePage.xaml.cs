using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Devices;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class ProfilePage : ContentPage
{
    private readonly SessionService _sessionService;
    private readonly SettingsService _settingsService;
    private bool _suppressIntervalChanged = false;
    private bool _suppressRandomizeToggle = false;
    private bool _suppressChatPriorityChanged = false;
    private bool _suppressScheduleUi = false;

    public ProfilePage()
    {
        InitializeComponent();
        _sessionService = new SessionService();
        _settingsService = new SettingsService();
    }

    private void OnSessionStateChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            RefreshProfileDisplay();
            await UpdateLoginButtonStateAsync();
        });
    }

    private Color GetThemeColor(string key, string fallbackHex = "#92979E")
    {
        if (Application.Current != null && Application.Current.Resources.TryGetValue(key, out var resource) && resource is Color color)
            return color;
        return Color.FromArgb(fallbackHex);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        SessionState.Changed -= OnSessionStateChanged;
        SessionState.Changed += OnSessionStateChanged;

        this.Opacity = 0;
        this.TranslationY = 12;
        await Task.WhenAll(
            this.FadeTo(1, 280, Easing.SinInOut),
            this.TranslateTo(0, 0, 280, Easing.SinInOut));

        LoadProfilePhoto();

        RefreshProfileDisplay();
        MaybeSyncProfile();

        SkipUnreachableSwitch.IsToggled = _settingsService.GetSkipUnreachableUsers();
        _suppressRandomizeToggle = true;
        try
        {
            RandomizeMessagesSwitch.IsToggled = _settingsService.GetRandomizeNormalMessages();
        }
        finally
        {
            _suppressRandomizeToggle = false;
        }
        SendOnBatteryLowSwitch.IsToggled = _settingsService.GetSendOnBatteryLow();

        _suppressChatPriorityChanged = true;
        ChatPriorityPicker.SelectedIndex = _settingsService.GetChatPriority() switch
        {
            SettingsService.ChatPriorityFriendsFirst => 1,
            SettingsService.ChatPriorityGroupsFirst => 2,
            _ => 0
        };
        _suppressChatPriorityChanged = false;

        _suppressScheduleUi = true;
        try
        {
            ScheduleSwitch.IsToggled = _settingsService.IsScheduled();
            FixedTimeSwitch.IsToggled = _settingsService.GetUseFixedTime();
            ScheduleTimePicker.Time = new TimeSpan(
                _settingsService.GetFixedTimeHour(),
                _settingsService.GetFixedTimeMinute(), 0);
        }
        finally
        {
            _suppressScheduleUi = false;
        }

        ScheduleOptionsPanel.IsVisible = ScheduleSwitch.IsToggled;
        TimePickerRow.IsVisible = FixedTimeSwitch.IsToggled;
        IntervalPanel.IsVisible = !FixedTimeSwitch.IsToggled;
        UpdateLateFixedTimeWarning();

        _suppressIntervalChanged = true;
        try
        {
            var hours = _settingsService.GetIntervalHours();
            IntervalHoursStepper.Value = hours;
            UpdateIntervalLabels();
        }
        finally
        {
            _suppressIntervalChanged = false;
        }

        VersionLabel.Text = $"v{AppInfo.Current.VersionString}";

        AndroidSchedulingPanel.IsVisible = true;

        await UpdateLoginButtonStateAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        SessionState.Changed -= OnSessionStateChanged;
        if (!TikTokProfileSync.IsRunning)
            TikTokWebViewHelper.TearDownLoginWebView(ProfileSyncWebView);
    }

    private void LoadProfilePhoto()
    {
        var photoPath = _sessionService.GetProfileImagePath();
        if (!string.IsNullOrEmpty(photoPath) && System.IO.File.Exists(photoPath))
        {
            ProfilePhoto.Source = ImageSource.FromFile(photoPath);
            ProfilePhoto.IsVisible = true;
            ProfileEmoji.IsVisible = false;
            ProfilePhoto.Clip = new EllipseGeometry
            {
                Center = new Point(28, 28),
                RadiusX = 28,
                RadiusY = 28
            };
        }
        else
        {
            ProfilePhoto.IsVisible = false;
            ProfileEmoji.IsVisible = true;
        }
    }

    /// <summary>Shows the TikTok nickname, username and avatar. These are read-only.</summary>
    private void RefreshProfileDisplay()
    {
        LoadProfilePhoto();

        var nickname = _sessionService.GetTikTokNickname();
        var username = _sessionService.GetTikTokUsername();

        ProfileNameLabel.Text = !string.IsNullOrWhiteSpace(nickname)
            ? nickname
            : !string.IsNullOrWhiteSpace(username) ? username : "ยังไม่ได้เชื่อมบัญชี";
        ProfileUsernameLabel.Text = string.IsNullOrWhiteSpace(username) ? string.Empty : $"@{username}";
    }

    private bool _profileSyncRequested;
    private static DateTime _lastProfileSyncAttemptUtc = DateTime.MinValue;
    private static readonly TimeSpan ProfileSyncCooldown = TimeSpan.FromMinutes(2);

    /// <summary>
    /// If the session is valid but the TikTok name or avatar was never saved, read them from
    /// the TikTok profile in a hidden WebView. Uses the saved cookies, so no login is needed.
    /// </summary>
    private void MaybeSyncProfile(int attempt = 0)
    {
        if (attempt == 0)
            _profileSyncRequested = false;

        if (_profileSyncRequested || TikTokProfileSync.IsRunning || !TikTokWebViewHelper.HasValidSessionCookie())
            return;

        // Avoid reloading TikTok on every page open when the profile still cannot be read.
        if (DateTime.UtcNow - _lastProfileSyncAttemptUtc < ProfileSyncCooldown)
            return;

        var photo = _sessionService.GetProfileImagePath();
        var hasPhoto = !string.IsNullOrEmpty(photo) && System.IO.File.Exists(photo);
        var hasNickname = !string.IsNullOrWhiteSpace(_sessionService.GetTikTokNickname());
        if (hasPhoto && hasNickname)
            return;

        if (!TikTokWebViewHelper.TryConfigureWebView(ProfileSyncWebView, AppConstants.DesktopChromeUserAgent))
        {
            if (attempt < 10)
                Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(300), () => MaybeSyncProfile(attempt + 1));
            return;
        }

        _profileSyncRequested = true;
        _lastProfileSyncAttemptUtc = DateTime.UtcNow;
        ProfileSyncWebView.Source = "https://www.tiktok.com/foryou";
    }

    private async void OnProfileSyncNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Url?.Contains("/login", StringComparison.OrdinalIgnoreCase) == true)
            return;

        // Give the TikTok page a moment to render its embedded profile data.
        await Task.Delay(1500);
        TikTokProfileSync.StartInBackground(ProfileSyncWebView, _sessionService,
            () => MainThread.BeginInvokeOnMainThread(RefreshProfileDisplay));
    }

    private async Task UpdateLoginButtonStateAsync()
    {
        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        await ApplyLoginButtonStateAsync(runReady);
    }

    private async Task ApplyLoginButtonStateAsync(bool isSessionValid)
    {
        await LoginButton.FadeTo(0.5, 100);

        if (isSessionValid)
        {
            LoginButton.Text = "เชื่อมต่อแล้ว";
            LoginButton.BackgroundColor = GetThemeColor("Success", "#22946E");
            LoginButton.IsEnabled = false;
            SessionDot.BackgroundColor = GetThemeColor("Success", "#22946E");
            SessionStatusLabel.Text = "เชื่อมต่อแล้ว";
            var lastCheck = _sessionService.GetLastCheckTime();
            SessionLastCheckLabel.Text = lastCheck.HasValue ? "ตรวจสอบล่าสุด " + lastCheck.Value.ToString("d MMM HH:mm", new System.Globalization.CultureInfo("th-TH")) : "";
        }
        else
        {
            LoginButton.Text = "เข้าสู่ระบบ TikTok";
            bool dark = Application.Current?.RequestedTheme == AppTheme.Dark;
            LoginButton.BackgroundColor = GetThemeColor(dark ? "PrimaryDark" : "Primary", dark ? "#F2F2F4" : "#1C1C1E");
            LoginButton.TextColor = GetThemeColor(dark ? "PrimaryDarkText" : "White", dark ? "#1C1C1E" : "#FFFFFF");
            LoginButton.IsEnabled = true;
            SessionDot.BackgroundColor = GetThemeColor("Error", "#9C2121");
            SessionStatusLabel.Text = "ยังไม่ได้เข้าสู่ระบบ";
            SessionLastCheckLabel.Text = "กดด้านล่างเพื่อเข้าสู่ระบบ";
        }

        await LoginButton.FadeTo(1.0, 200);
    }

    private async void UpdateLoginButtonState(bool isSessionValid)
    {
        await ApplyLoginButtonStateAsync(isSessionValid);
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new LoginPage());
        await UpdateLoginButtonStateAsync();
    }

    /// <summary>Tapping a row's text flips its switch, with light haptic feedback.</summary>
    private void OnToggleRowTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not Switch toggle)
            return;

        HapticFeedback.Default.Perform(HapticFeedbackType.Click);
        toggle.IsToggled = !toggle.IsToggled;
    }

    /// <summary>Fades an options panel in or out instead of letting it jump into place.</summary>
    private async void AnimatePanel(VisualElement panel, bool show)
    {
        if (show)
        {
            if (panel.IsVisible && panel.Opacity >= 1)
                return;
            panel.Opacity = 0;
            panel.IsVisible = true;
            await panel.FadeTo(1, 220, Easing.CubicOut);
        }
        else
        {
            if (!panel.IsVisible)
                return;
            await panel.FadeTo(0, 150, Easing.CubicIn);
            panel.IsVisible = false;
        }
    }

    private void OnScheduleToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressScheduleUi)
            return;

        AnimatePanel(ScheduleOptionsPanel, e.Value);
        _settingsService.SetScheduled(e.Value);
        UpdateLateFixedTimeWarning();
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        if (e.Value)
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
        else
            TiktokStreakSaver.Platforms.Android.StreakScheduler.CancelSchedule(context);
    }

    private void OnFixedTimeToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressScheduleUi)
            return;

        _settingsService.SetUseFixedTime(e.Value);
        AnimatePanel(TimePickerRow, e.Value);
        AnimatePanel(IntervalPanel, !e.Value);
        UpdateLateFixedTimeWarning();
        if (_settingsService.IsScheduled())
        {
            var context = Platform.CurrentActivity ?? Android.App.Application.Context;
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
        }
    }

    private void OnTimePickerChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TimePicker.Time)) return;
        if (_suppressScheduleUi) return;

        var time = ScheduleTimePicker.Time;
        _settingsService.SetFixedTimeHour(time.Hours);
        _settingsService.SetFixedTimeMinute(time.Minutes);
        UpdateLateFixedTimeWarning();
        if (_settingsService.IsScheduled() && _settingsService.GetUseFixedTime())
        {
            var context = Platform.CurrentActivity ?? Android.App.Application.Context;
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(context);
        }
    }

    private void UpdateLateFixedTimeWarning()
    {
        var show = ScheduleSwitch.IsToggled
                   && FixedTimeSwitch.IsToggled
                   && ScheduleTimeCalculator.NeedsLateFixedTimeWarning(
                       ScheduleTimePicker.Time.Hours,
                       ScheduleTimePicker.Time.Minutes,
                       SettingsService.MaxRetriesPerDay);
        LateFixedTimeWarningLabel.IsVisible = show;
    }

    private void OnIntervalHoursChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_suppressIntervalChanged) return;
        var hours = (int)Math.Round(e.NewValue);
        _settingsService.SetIntervalHours(hours);
        UpdateIntervalLabels();
        if (_settingsService.IsScheduled())
        {
            var ctx = Platform.CurrentActivity ?? Android.App.Application.Context;
            TiktokStreakSaver.Platforms.Android.StreakScheduler.ScheduleNextRun(ctx);
        }
    }

    private void UpdateIntervalLabels()
    {
        var hours = _settingsService.GetIntervalHours();
        IntervalHoursValueLabel.Text = hours.ToString();
        IntervalSummaryLabel.Text = hours == 1
            ? "ทุก 1 ชั่วโมงระหว่างแต่ละรอบอัตโนมัติ"
            : $"ทุก {hours} ชั่วโมงระหว่างแต่ละรอบอัตโนมัติ";
    }

    private void OnSkipUnreachableToggled(object? sender, ToggledEventArgs e)
    {
        _settingsService.SetSkipUnreachableUsers(e.Value);
    }

    private void OnRandomizeMessagesToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressRandomizeToggle)
            return;

        _settingsService.SetRandomizeNormalMessages(e.Value);
        SessionState.NotifyChanged();
    }

    private void OnChatPriorityChanged(object? sender, EventArgs e)
    {
        if (_suppressChatPriorityChanged)
            return;

        var value = ChatPriorityPicker.SelectedIndex switch
        {
            1 => SettingsService.ChatPriorityFriendsFirst,
            2 => SettingsService.ChatPriorityGroupsFirst,
            _ => SettingsService.ChatPriorityMixed
        };
        _settingsService.SetChatPriority(value);
    }

    private void OnSendOnBatteryLowToggled(object? sender, ToggledEventArgs e)
    {
        _settingsService.SetSendOnBatteryLow(e.Value);
    }

    private async void OnAboutClicked(object? sender, EventArgs e)
    {
        string currentVersion = AppInfo.Current.VersionString;
        await Navigation.PushModalAsync(new AboutPopupPage("เกี่ยวกับแอป", currentVersion));
    }

    private async void OnPrivacyPolicyClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new PrivacyPage());
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("ออกจากระบบ", "ระบบจะล้างการเชื่อมต่อ TikTok คุณต้องเข้าสู่ระบบใหม่ก่อนเริ่มการทำงานอัตโนมัติ", "ออกจากระบบ", "ยกเลิก");
        if (confirm)
        {
            _sessionService.ClearSession();
            UpdateLoginButtonState(false);
        }
    }
}
