using Microsoft.Maui.Controls.Shapes;
using TiktokStreakSaver.Models;
using TiktokStreakSaver.Services;
using TiktokStreakSaver.Services.Storage;
using TiktokStreakSaver.Views;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class DashboardPage : ContentPage
{
    private readonly SettingsService _settingsService;
    private readonly SessionService _sessionService;
    private bool _isAppInForeground = false;
    private bool _suppressMessagePersist;
    private bool _messageSettingsLoaded;
    private string _messageDraft = string.Empty;
    private IDispatcherTimer? _statusTimer;
    private readonly NormalProgressDrawable _normalProgressDrawable;
    private string _lastLiveLogText = string.Empty;

    public DashboardPage()
    {
        InitializeComponent();
        _settingsService = new SettingsService();
        _sessionService = new SessionService();

        _normalProgressDrawable = new NormalProgressDrawable();
        OverviewProgressGraphicsView.Drawable = _normalProgressDrawable;
    }

    private void OnSessionStateChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await RefreshSessionUiAsync();
            ApplyMessageEditorMode(GetIsRunInProgress());
        });
    }

    private static bool GetIsRunInProgress()
    {
        return TiktokStreakSaver.Platforms.Android.Services.StreakService.IsRunning;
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
        _isAppInForeground = true;
        SessionState.Changed -= OnSessionStateChanged;
        SessionState.Changed += OnSessionStateChanged;


        this.Opacity = 0;
        this.TranslationY = 12;
        await Task.WhenAll(
            this.FadeTo(1, 280, Easing.SinInOut),
            this.TranslateTo(0, 0, 280, Easing.SinInOut));

        GreetingLabel.Text = BuildGreeting();

        LoadProfilePhoto();
        await RefreshSessionUiAsync();
        LoadSettings();
        UpdateStatus();

        await EvaluatePermissionsAsync();

        if (_statusTimer == null)
        {
            _statusTimer = Dispatcher.CreateTimer();
            _statusTimer.Interval = TimeSpan.FromSeconds(1);
            _statusTimer.Tick += OnStatusTimerTick;
        }
        _statusTimer.Start();
        OnStatusTimerTick(null, EventArgs.Empty);

        _ = CheckStartupPopupAsync();
    }

    protected override void OnDisappearing()
    {
        if (MessageEditor.IsFocused)
            MessageEditor.Unfocus();

        PersistMessageText();
        base.OnDisappearing();
        _isAppInForeground = false;
        SessionState.Changed -= OnSessionStateChanged;
        if (_statusTimer != null)
        {
            _statusTimer.Stop();
            _statusTimer.Tick -= OnStatusTimerTick;
            _statusTimer = null;
        }
    }

    private void LoadProfilePhoto()
    {
        var photoPath = _sessionService.GetProfileImagePath();
        if (!string.IsNullOrEmpty(photoPath) && System.IO.File.Exists(photoPath))
        {
            ProfileAvatarImage.Source = ImageSource.FromFile(photoPath);
            ProfileAvatarImage.IsVisible = true;
            ProfileAvatarEmoji.IsVisible = false;
            ProfileAvatarImage.Clip = new EllipseGeometry
            {
                Center = new Point(22, 22),
                RadiusX = 22,
                RadiusY = 22
            };
        }
        else
        {
            ProfileAvatarImage.IsVisible = false;
            ProfileAvatarEmoji.IsVisible = true;
        }
    }

    private void UpdateSessionIndicator(bool runReady)
    {
        MasterRunButton.IsEnabled = true;
        MasterRunButton.Opacity = 1.0;
        MasterRunButton.Text = runReady ? "เริ่มทำงาน" : "ต้องเข้าสู่ระบบ";
    }

    private async Task RefreshSessionUiAsync()
    {
        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        UpdateSessionIndicator(runReady);
    }

    private void OnStatusTimerTick(object? sender, EventArgs e)
    {
        bool isRunning = GetIsRunInProgress();
        RunButtonsContainer.IsVisible = !isRunning;
        StopServiceButton.IsVisible = isRunning;

        ApplyMessageEditorMode(isRunning);

        UpdateStatus();
        _ = UpdateLiveLogsAsync(isRunning);
    }

    private async Task UpdateLiveLogsAsync(bool isRunning)
    {
        List<string> logs;
        logs = TiktokStreakSaver.Platforms.Android.Services.StreakService.GetLogs();

        var text = string.Join(Environment.NewLine, logs.TakeLast(35));
        LiveLogPanel.IsVisible = isRunning && !string.IsNullOrWhiteSpace(text);
        if (string.Equals(text, _lastLiveLogText, StringComparison.Ordinal))
            return;

        _lastLiveLogText = text;
        LiveLogLabel.Text = text;
        if (!LiveLogPanel.IsVisible)
            return;

        await Task.Delay(50);
        if (LiveLogPanel.IsVisible)
            await LiveLogScrollView.ScrollToAsync(LiveLogLabel, ScrollToPosition.End, false);
    }

    private void PersistMessageText()
    {
        if (_suppressMessagePersist)
            return;

        var text = _messageDraft;
        if (string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(MessageEditor.Text))
            text = MessageEditor.Text;

        _settingsService.SetMessageText(text ?? string.Empty);
    }

    private void SetMessageEditorText(string text)
    {
        _messageDraft = text;

        if (string.Equals(MessageEditor.Text, text, StringComparison.Ordinal))
            return;

        _suppressMessagePersist = true;
        try
        {
            MessageEditor.Text = text;
        }
        finally
        {
            _suppressMessagePersist = false;
        }
    }

    private void ApplyMessageEditorMode(bool isRunning)
    {
        var isRandomized = _settingsService.GetRandomizeNormalMessages();
        CustomMessagePanel.IsVisible = !isRandomized;
        RandomizeModeHint.IsVisible = isRandomized;
        MessageEditor.IsEnabled = !isRunning && !isRandomized;
        MessageEditor.Opacity = isRunning ? 0.6 : 1.0;
    }

    private static string NormalizeVersion(string raw)
        => raw.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? raw.Substring(1) : raw;

    private async Task CheckStartupPopupAsync()
    {
        try
        {
            if (!_isAppInForeground) return;
            if (Navigation.ModalStack.Any(p => p is AboutPopupPage)) return;

            string currentVersion = NormalizeVersion(AppInfo.Current.VersionString);
            string lastAppSeen = NormalizeVersion(Preferences.Default.Get("LastAppVersionSeen", string.Empty));
            if (string.IsNullOrEmpty(lastAppSeen) || lastAppSeen != currentVersion)
            {
                Preferences.Default.Set("LastAppVersionSeen", currentVersion);
                await MainThread.InvokeOnMainThreadAsync(async () =>
                    await Navigation.PushModalAsync(new AboutPopupPage("ยินดีต้อนรับ", currentVersion)));
            }
        }
        catch { }
    }

    private void LoadSettings()
    {
        if (!_messageSettingsLoaded)
        {
            SetMessageEditorText(_settingsService.GetMessageText());
            _messageSettingsLoaded = true;
        }

        ApplyMessageEditorMode(GetIsRunInProgress());
    }

    private void UpdateStatus()
    {
        var isScheduled = _settingsService.IsAutomationActive();
        var lastRun = _settingsService.GetLastRunTime();
        if (lastRun.HasValue)
        {
            var timeSince = DateTime.Now - lastRun.Value;
            if (timeSince.TotalMinutes < 60) LastRunLabel.Text = $"{(int)timeSince.TotalMinutes} นาทีที่แล้ว";
            else if (timeSince.TotalHours < 24) LastRunLabel.Text = $"{(int)timeSince.TotalHours} ชั่วโมงที่แล้ว";
            else LastRunLabel.Text = lastRun.Value.ToString("d MMM HH:mm", new System.Globalization.CultureInfo("th-TH"));
        }
        else LastRunLabel.Text = "ยังไม่เคย";

        if (isScheduled)
        {
            var nextLabel = FormatNextRun(_settingsService.GetNextRunTime());
            NextRunLabel.Text = _settingsService.GetLastRunFailed()
                ? $"Retry · {nextLabel}"
                : nextLabel;
        }
        else NextRunLabel.Text = "ยังไม่ได้ตั้งเวลา";

        var history = _settingsService.GetRunHistory();
        var currentEnabledFriends = _settingsService.GetEnabledFriends();
        var enabledIds = currentEnabledFriends.Select(friend => friend.Id).ToHashSet(StringComparer.Ordinal);
        var todayRuns = history
            .Where(result => result.RunTime.Date == DateTime.Today)
            .OrderByDescending(result => result.RunTime)
            .ToList();
        var todayResults = todayRuns
            .SelectMany(result => result.FriendResults)
            .Where(result => enabledIds.Contains(result.FriendId))
            .ToList();

        bool ranToday = todayRuns.Count > 0;

        int sentToday = todayResults
            .Where(result => result.Success)
            .Select(result => result.FriendId)
            .Distinct(StringComparer.Ordinal)
            .Count();
        int successPercent = 0;
        int attemptedToday = todayResults
            .Select(result => result.FriendId)
            .Distinct(StringComparer.Ordinal)
            .Count();
        if (attemptedToday > 0)
        {
            successPercent = (int)((double)sentToday / attemptedToday * 100);
        }

        int remainingToday = Math.Max(0, currentEnabledFriends.Count - sentToday);
        string progressText = $"{sentToday}/{currentEnabledFriends.Count}";
        float progressFraction = currentEnabledFriends.Count > 0 ? (float)sentToday / currentEnabledFriends.Count : 0f;

        OverviewSentLabel.Text = sentToday.ToString();
        OverviewSuccessLabel.Text = ranToday ? $"{successPercent}%" : "--";
        OverviewRemainingLabel.Text = remainingToday.ToString();

        OverviewProgressLabel.Text = progressText;
        _normalProgressDrawable.Progress = progressFraction;
        _normalProgressDrawable.IsDarkTheme = Application.Current?.RequestedTheme == AppTheme.Dark;
        OverviewProgressGraphicsView.Invalidate();

        RetryFailedButton.IsVisible = GetRetryableFailedFriendIds(history, currentEnabledFriends).Count > 0;
    }

    private static List<string> GetRetryableFailedFriendIds(
        IEnumerable<StreakRunResult> history,
        IEnumerable<FriendConfig> enabledFriends)
    {
        var enabledIds = enabledFriends
            .Select(friend => friend.Id)
            .ToHashSet(StringComparer.Ordinal);
        var latestByFriend = new Dictionary<string, FriendMessageResult>(StringComparer.Ordinal);

        foreach (var result in history
                     .Where(result => result.RunTime.Date == DateTime.Today)
                     .OrderByDescending(result => result.RunTime)
                     .SelectMany(result => result.FriendResults))
        {
            if (!string.IsNullOrWhiteSpace(result.FriendId) && enabledIds.Contains(result.FriendId))
                latestByFriend.TryAdd(result.FriendId, result);
        }

        return latestByFriend
            .Where(pair => !pair.Value.Success)
            .Select(pair => pair.Key)
            .ToList();
    }

    /// <summary>
    /// Human-readable next-run label.
    /// Imminent runs use a relative phrasing ("Now", "In 12 minutes"); future runs are anchored to
    /// the calendar day ("Today at 09:00", "Tomorrow at 09:00", "Wed, May 14 at 09:00") so the
    /// fixed-daily-schedule mode reads naturally even when the next run is up to a day away.
    /// </summary>
    private string BuildGreeting()
    {
        var name = _sessionService.GetDisplayName();
        return string.IsNullOrWhiteSpace(name) ? "สวัสดี" : $"สวัสดี, {name}";
    }

    private static string FormatNextRun(DateTime nextRun)
    {
        var now = DateTime.Now;
        var timeUntil = nextRun - now;

        if (timeUntil.TotalSeconds < 30)
            return "ตอนนี้";
        if (timeUntil.TotalMinutes < 1)
            return "อีกไม่ถึง 1 นาที";
        if (timeUntil.TotalMinutes < 60)
            return $"อีก {(int)timeUntil.TotalMinutes} นาที";

        var time = nextRun.ToString("HH:mm");
        var nextDate = nextRun.Date;
        var today = now.Date;

        if (nextDate == today)
            return $"วันนี้ เวลา {time}";
        if (nextDate == today.AddDays(1))
            return $"พรุ่งนี้ เวลา {time}";

        return nextRun.ToString("d MMM", new System.Globalization.CultureInfo("th-TH")) + $" เวลา {time}";
    }

    private void OnMessageChanged(object? sender, TextChangedEventArgs e)
    {
        if (_suppressMessagePersist)
            return;

        _messageDraft = e.NewTextValue ?? string.Empty;
        _settingsService.SetMessageText(_messageDraft);
    }

    private void OnMessageUnfocused(object? sender, FocusEventArgs e)
    {
        _messageDraft = MessageEditor.Text ?? _messageDraft;
        PersistMessageText();
    }

    private void OnMessageCompleted(object? sender, EventArgs e)
    {
        _messageDraft = MessageEditor.Text ?? _messageDraft;
        PersistMessageText();
    }

    private async void OnMasterRunClicked(object? sender, EventArgs e)
    {
        await MasterRunButton.ScaleTo(0.94, 60, Easing.CubicIn);
        await MasterRunButton.ScaleTo(1.0, 100, Easing.CubicOut);

        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        UpdateSessionIndicator(runReady);
        if (!runReady)
        {
            await Navigation.PushAsync(new LoginPage());
            return;
        }

        var friends = _settingsService.GetEnabledFriends();
        if (friends.Count == 0)
        {
            await DisplayAlert("ยังไม่มีเพื่อน", "กรุณาเพิ่มเพื่อนหรือกลุ่มอย่างน้อยหนึ่งรายการก่อนเริ่มทำงาน", "ตกลง");
            return;
        }

        var confirm = await DisplayAlert(
            "เริ่มทำงาน",
            $"This will send your streak message to {friends.Count} friend{(friends.Count != 1 ? "s" : "")}. Continue?",
            "เริ่ม", "ยกเลิก");
        if (!confirm) return;

        _messageDraft = MessageEditor.Text ?? _messageDraft;
        PersistMessageText();

        bool permissionGranted = await RequestNotificationPermission();
        if (!permissionGranted) return;

        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        bool started = TiktokStreakSaver.Platforms.Android.StreakScheduler.RunNow(context);
        if (started)
        {
            await DisplayAlert("เริ่มแล้ว", "เริ่มส่งสตรีคแล้ว ดูความคืบหน้าได้จากการแจ้งเตือน", "ตกลง");
            UpdateStatus();
        }
        else
        {
            await DisplayAlert("กำลังทำงานอยู่", "มีงานกำลังทำงานอยู่ กรุณารอให้เสร็จก่อน", "ตกลง");
        }
    }

    private async void OnRetryFailedClicked(object? sender, EventArgs e)
    {
        bool runReady = await SessionRefreshHelper.RefreshAndGetRunReadyAsync(_sessionService);
        UpdateSessionIndicator(runReady);
        if (!runReady)
        {
            await Navigation.PushAsync(new LoginPage());
            return;
        }

        var failedIds = GetRetryableFailedFriendIds(
            _settingsService.GetRunHistory(),
            _settingsService.GetEnabledFriends());
        if (failedIds.Count == 0)
        {
            RetryFailedButton.IsVisible = false;
            await DisplayAlert("ไม่มีรายการให้ลองใหม่", "วันนี้ไม่มีรายการที่ส่งไม่สำเร็จและเปิดใช้งานอยู่", "ตกลง");
            return;
        }

        var confirm = await DisplayAlert(
            "ลองส่งที่ไม่สำเร็จอีกครั้ง",
            $"Retry {failedIds.Count} failed target{(failedIds.Count == 1 ? string.Empty : "s")} now?",
            "ลองใหม่",
            "ยกเลิก");
        if (!confirm)
            return;

        if (!await RequestNotificationPermission())
            return;

        _messageDraft = MessageEditor.Text ?? _messageDraft;
        PersistMessageText();

        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        bool started = TiktokStreakSaver.Platforms.Android.StreakScheduler.RunFailedTargets(context, failedIds);
        if (started)
        {
            await DisplayAlert("เริ่มแล้ว", "เริ่มลองส่งรายการที่ไม่สำเร็จแล้ว ดูความคืบหน้าได้จากการแจ้งเตือน", "ตกลง");
            UpdateStatus();
        }
        else
        {
            await DisplayAlert("กำลังทำงานอยู่", "มีงานกำลังทำงานอยู่ หรือไม่มีรายการให้ลองใหม่", "ตกลง");
        }
    }

    private async void OnStopServiceClicked(object? sender, EventArgs e)
    {
        await StopServiceButton.ScaleTo(0.94, 60, Easing.CubicIn);
        await StopServiceButton.ScaleTo(1.0, 100, Easing.CubicOut);
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        TiktokStreakSaver.Platforms.Android.StreakScheduler.StopService(context);
    }

    private async void OnRefreshing(object? sender, EventArgs e)
    {
        GreetingLabel.Text = BuildGreeting();
        LoadProfilePhoto();
        await RefreshSessionUiAsync();
        LoadSettings();
        UpdateStatus();
        await EvaluatePermissionsAsync();
        MainRefreshView.IsRefreshing = false;
    }

    private async Task EvaluatePermissionsAsync()
    {
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        bool exactAlarmGranted = TiktokStreakSaver.Platforms.Android.StreakScheduler.CanScheduleExactAlarms(context);
        bool batteryOptGranted = TiktokStreakSaver.Platforms.Android.StreakScheduler.IsIgnoringBatteryOptimizations(context);
        bool notificationGranted = true;
        if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Tiramisu)
        {
            var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
            notificationGranted = (status == PermissionStatus.Granted);
        }
        BtnExactAlarm.IsVisible = !exactAlarmGranted;
        BtnBatteryOpt.IsVisible = !batteryOptGranted;
        BtnNotification.IsVisible = !notificationGranted;
        PermissionsPanel.IsVisible = !exactAlarmGranted || !batteryOptGranted || !notificationGranted;
    }

    private void OnRequestExactAlarmClicked(object? sender, EventArgs e)
    {
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        TiktokStreakSaver.Platforms.Android.StreakScheduler.RequestExactAlarmPermission(context);
    }

    private void OnRequestBatteryOptimizationClicked(object? sender, EventArgs e)
    {
        var context = Platform.CurrentActivity ?? Android.App.Application.Context;
        TiktokStreakSaver.Platforms.Android.StreakScheduler.RequestBatteryOptimizationExemption(context);
    }

    private async void OnRequestNotificationClicked(object? sender, EventArgs e)
    {
        await RequestNotificationPermission();
        await EvaluatePermissionsAsync();
    }

    private async Task<bool> RequestNotificationPermission()
    {
        if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Tiramisu)
        {
            var status = await Permissions.RequestAsync<Permissions.PostNotifications>();
            if (status != PermissionStatus.Granted)
            {
                await DisplayAlert("ต้องอนุญาตก่อน", "ต้องอนุญาตการแจ้งเตือนเพื่อแสดงสถานะขณะส่งสตรีค", "ตกลง");
                return false;
            }
        }
        return true;
    }

}
