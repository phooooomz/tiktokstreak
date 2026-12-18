using System.Collections.ObjectModel;
using System.Text.Json;
using TiktokStreakSaver.Models;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Pages;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class ChatScanPage : ContentPage
{
    private const int MaxScanAttempts = 5;
    private static readonly TimeSpan ScanDelayAfterLoad = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    // Reads the conversation list WITHOUT opening any chat, so no messages get marked as read.
    // Group vs DM is a best guess from the list item: a profile link means a DM; several avatars
    // and no link means a group. The user reviews every row before anything is saved.
    // NOTE: TikTok's markup changes, so check these selectors against the live page if scanning stops working.
    private const string ScanChatListScript = """
    (function () {
      var items = document.querySelectorAll(
        "[data-e2e*='conversation-item'], [data-e2e*='dm-new-conversation-item']");
      var out = [];
      var seen = {};
      for (var i = 0; i < items.length; i++) {
        var it = items[i];
        var username = '';
        var link = it.querySelector('a[href*="/@"]');
        if (link) {
          var m = (link.getAttribute('href') || '').match(/\/@([^\/?#]+)/);
          if (m) username = m[1];
        }
        var nameEl = it.querySelector('[class*="Name"], [class*="name"], [data-e2e*="name"]');
        var raw = (nameEl ? nameEl.textContent : it.textContent) || '';
        var name = raw.trim().split('\n')[0].substring(0, 60);
        if (!name && !username) continue;
        var key = username || name;
        if (seen[key]) continue;
        seen[key] = true;
        var imgCount = it.querySelectorAll('img').length;
        out.push({
          name: name,
          username: username,
          isGroup: !username && imgCount > 1
        });
      }
      return JSON.stringify(out);
    })();
    """;

    private readonly SettingsService _settingsService = new();
    private readonly ObservableCollection<ScannedChat> _chats = new();
    private EventHandler? _handlerChanged;
    private bool _scanning;
    private bool _leaving;
    private CancellationTokenSource? _scanCts;

    public ChatScanPage()
    {
        InitializeComponent();
        ChatList.ItemsSource = _chats;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!TikTokWebViewHelper.HasValidSessionCookie())
        {
            await DisplayAlert("ยังไม่ได้เข้าสู่ระบบ",
                "กรุณาเข้าสู่ระบบ TikTok ก่อน จึงจะดึงรายการแชตได้", "ตกลง");
            await LeavePageAsync();
            return;
        }

        LoadWebView();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _scanCts?.Cancel();
        if (_handlerChanged != null)
        {
            ScanWebView.HandlerChanged -= _handlerChanged;
            _handlerChanged = null;
        }
        TikTokWebViewHelper.TearDownLoginWebView(ScanWebView);
    }

    private void LoadWebView()
    {
        var ua = AppConstants.DesktopChromeUserAgent;

        if (TikTokWebViewHelper.TryConfigureWebView(ScanWebView, ua))
        {
            ScanWebView.Source = TikTokWebViewHelper.MessagesUrl;
            return;
        }

        _handlerChanged = (_, _) =>
        {
            if (!TikTokWebViewHelper.TryConfigureWebView(ScanWebView, ua))
                return;

            ScanWebView.HandlerChanged -= _handlerChanged;
            _handlerChanged = null;
            ScanWebView.Source = TikTokWebViewHelper.MessagesUrl;
        };
        ScanWebView.HandlerChanged += _handlerChanged;
    }

    private async void OnScanWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Url?.Contains("/login", StringComparison.OrdinalIgnoreCase) == true)
        {
            StatusLabel.Text = "ต้องเข้าสู่ระบบ TikTok ก่อน";
            return;
        }

        // The message list is rendered after the page loads, so give it a moment first.
        await Task.Delay(ScanDelayAfterLoad);
        await ScanAsync();
    }

    private async void OnRescanClicked(object? sender, EventArgs e)
    {
        if (_scanning)
            return;
        await ScanAsync();
    }

    private async Task ScanAsync()
    {
        if (_scanning || _leaving)
            return;

        _scanning = true;
        _scanCts?.Cancel();
        _scanCts = new CancellationTokenSource();
        var token = _scanCts.Token;

        try
        {
            StatusLabel.Text = "กำลังสแกนรายการแชต...";

            List<ScannedChat> found = new();
            for (int attempt = 1; attempt <= MaxScanAttempts; attempt++)
            {
                if (token.IsCancellationRequested)
                    return;

                found = await ReadChatListAsync();
                if (found.Count > 0)
                    break;

                await Task.Delay(RetryDelay, token);
            }

            _chats.Clear();
            foreach (var chat in found)
                _chats.Add(chat);

            StatusLabel.Text = found.Count > 0
                ? $"พบ {found.Count} รายการ เลือกที่ต้องการแล้วกดเพิ่ม"
                : "ไม่พบรายการแชต ลองเปิดหน้าข้อความใน TikTok แล้วกดสแกนอีกครั้ง";
        }
        catch (OperationCanceledException)
        {
            // A newer scan replaced this one.
        }
        finally
        {
            _scanning = false;
        }
    }

    private async Task<List<ScannedChat>> ReadChatListAsync()
    {
        try
        {
            var raw = await ScanWebView.EvaluateJavaScriptAsync(ScanChatListScript);
            return ParseChats(raw);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Chat scan failed: {ex.Message}");
            return new List<ScannedChat>();
        }
    }

    private static List<ScannedChat> ParseChats(string? raw)
    {
        var result = new List<ScannedChat>();
        if (string.IsNullOrWhiteSpace(raw) || raw == "null")
            return result;

        try
        {
            // EvaluateJavaScriptAsync returns the JS string JSON-encoded, so decode twice.
            var inner = JsonSerializer.Deserialize<string>(raw);
            if (string.IsNullOrWhiteSpace(inner))
                return result;

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var dtos = JsonSerializer.Deserialize<List<ScannedChatDto>>(inner, options);
            if (dtos == null)
                return result;

            foreach (var dto in dtos)
            {
                var hasUsername = !string.IsNullOrWhiteSpace(dto.Username);
                result.Add(new ScannedChat
                {
                    Name = dto.Name?.Trim() ?? string.Empty,
                    Username = dto.Username?.Trim().TrimStart('@') ?? string.Empty,
                    IsGroup = dto.IsGroup,
                    // Pre-select only what can actually be saved: a DM with a username, or a likely group.
                    IsSelected = dto.IsGroup || hasUsername
                });
            }
        }
        catch
        {
            // Malformed payload: treat as nothing found.
        }

        return result;
    }

    private async void OnAddSelectedClicked(object? sender, EventArgs e)
    {
        var selected = _chats.Where(c => c.IsSelected).ToList();
        if (selected.Count == 0)
        {
            await DisplayAlert("ยังไม่ได้เลือก", "กรุณาเลือกอย่างน้อยหนึ่งรายการ", "ตกลง");
            return;
        }

        var existing = _settingsService.GetFriendsList();
        int added = 0, duplicate = 0, skipped = 0;

        foreach (var chat in selected)
        {
            if (chat.IsGroup)
            {
                if (string.IsNullOrWhiteSpace(chat.Name))
                {
                    skipped++;
                    continue;
                }

                if (existing.Any(f => f.IsGroup && f.DisplayName.Equals(chat.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    duplicate++;
                    continue;
                }

                existing.Add(new FriendConfig
                {
                    IsGroup = true,
                    DisplayName = chat.Name,
                    Username = string.Empty
                });
            }
            else
            {
                if (string.IsNullOrWhiteSpace(chat.Username))
                {
                    skipped++;
                    continue;
                }

                if (existing.Any(f => !f.IsGroup && f.Username.Equals(chat.Username, StringComparison.OrdinalIgnoreCase)))
                {
                    duplicate++;
                    continue;
                }

                existing.Add(new FriendConfig
                {
                    IsGroup = false,
                    Username = chat.Username,
                    DisplayName = chat.Name
                });
            }

            added++;
        }

        _settingsService.SaveFriendsList(existing);

        await DisplayAlert("เพิ่มเรียบร้อย",
            $"เพิ่มแล้ว {added} รายการ\nมีอยู่แล้ว {duplicate} รายการ\nข้าม {skipped} รายการ", "ตกลง");
        await LeavePageAsync();
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await LeavePageAsync();

    private async Task LeavePageAsync()
    {
        if (_leaving)
            return;
        _leaving = true;

        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
    }

    private sealed class ScannedChatDto
    {
        public string? Name { get; set; }
        public string? Username { get; set; }
        public bool IsGroup { get; set; }
    }
}
