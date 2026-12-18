using Microsoft.Maui.Controls.Shapes;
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
            await UpdateLoginButtonStateAsync());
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

        DisplayNameEntry.Text = _sessionService.GetDisplayName();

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

    private async void OnProfilePhotoTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "เลือกรูปภาพ"
            });

            if (result != null)
            {
                var newFile = System.IO.Path.Combine(FileSystem.AppDataDirectory, result.FileName);
                var oldPath = _sessionService.GetProfileImagePath();
                if (!string.IsNullOrEmpty(oldPath) && oldPath != newFile && System.IO.File.Exists(oldPath))
                {
                    try { System.IO.File.Delete(oldPath); } catch { }
                }

                using (var stream = await result.OpenReadAsync())
                using (var newStream = System.IO.File.Create(newFile))
                    await stream.CopyToAsync(newStream);

                _sessionService.SetProfileImagePath(newFile);
                _sessionService.SetCustomProfilePhoto(true);
                LoadProfilePhoto();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("รูปโปรไฟล์", $"เลือกรูปไม่สำเร็จ: {ex.Message}", "OK");
        }
    }

    private void OnDisplayNameChanged(object? sender, EventArgs e)
    {
        var text = (DisplayNameEntry.Text ?? string.Empty).Trim();
        // Store only a name the user actually changed; otherwise keep following TikTok's name.
        _sessionService.SetDisplayName(text == _sessionService.GetTikTokNickname() ? string.Empty : text);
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
            LoginButton.Text = "Session OK";
            LoginButton.BackgroundColor = GetThemeColor("Success", "#22946E");
            LoginButton.IsEnabled = false;
            SessionDot.BackgroundColor = GetThemeColor("Success", "#22946E");
            SessionStatusLabel.Text = "Session active";
            var lastCheck = _sessionService.GetLastCheckTime();
            SessionLastCheckLabel.Text = lastCheck.HasValue ? $"Verified {lastCheck.Value:MMM dd, HH:mm}" : "";
        }
        else
        {
            LoginButton.Text = "Login to TikTok";
            LoginButton.BackgroundColor = GetThemeColor("Primary", "#1A1B1E");
            LoginButton.IsEnabled = true;
            SessionDot.BackgroundColor = GetThemeColor("Error", "#9C2121");
            SessionStatusLabel.Text = "Not logged in";
            SessionLastCheckLabel.Text = "Tap below to login";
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

    private void OnScheduleToggled(object? sender, ToggledEventArgs e)
    {
        if (_suppressScheduleUi)
            return;

        ScheduleOptionsPanel.IsVisible = e.Value;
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
        TimePickerRow.IsVisible = e.Value;
        IntervalPanel.IsVisible = !e.Value;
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
            ? "Every hour between automatic runs."
            : $"Every {hours} hours between automatic runs.";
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
