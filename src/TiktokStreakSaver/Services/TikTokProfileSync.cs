using System.Net.Http;
using System.Text.Json;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Internals;

namespace TiktokStreakSaver.Services;

/// <summary>
/// Reads the logged-in TikTok account's nickname and avatar from the login WebView,
/// then stores them through SessionService. Runs in the background so the login page
/// can close immediately after login is detected.
/// </summary>
[Preserve(AllMembers = true)]
public static class TikTokProfileSync
{
    private const int MaxAttempts = 10;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan OverallTimeout = TimeSpan.FromSeconds(45);

    private static bool _running;

    /// <summary>True while a background sync is using a WebView.</summary>
    public static bool IsRunning => _running;

    // Returns a JSON string, or an empty string if the profile is not on the page yet.
    // Strategy:
    //   1. Read the embedded page state TikTok ships with every page (rehydration / SIGI_STATE)
    //      and find the user object (uniqueId + nickname). This does not depend on DOM layout.
    //   2. Fall back to DOM selectors if that state is not present.
    // NOTE: TikTok's markup changes, so check these against the live page if sync stops working.
    private const string ReadProfileScript = """
    (function () {
      function isUser(o) {
        return !!o && typeof o === 'object' &&
          typeof o.uniqueId === 'string' && o.uniqueId.length > 0 &&
          typeof o.nickname === 'string';
      }
      function find(o, depth) {
        if (!o || typeof o !== 'object' || depth > 10) return null;
        if (isUser(o)) return o;
        var keys = Object.keys(o);
        for (var i = 0; i < keys.length; i++) {
          var r = find(o[keys[i]], depth + 1);
          if (r) return r;
        }
        return null;
      }
      function readJsonScript(id) {
        var el = document.getElementById(id);
        if (!el) return null;
        try { return JSON.parse(el.textContent); } catch (e) { return null; }
      }

      var user = null;
      try { user = find(readJsonScript('__UNIVERSAL_DATA_FOR_REHYDRATION__'), 0); } catch (e) {}
      if (!user) {
        try { user = find(window.SIGI_STATE, 0); } catch (e) {}
      }
      if (user) {
        var av = user.avatarLarger || user.avatarMedium || user.avatarThumb || '';
        return JSON.stringify({ username: user.uniqueId, nickname: user.nickname || '', avatar: av });
      }

      var link = document.querySelector('[data-e2e="nav-profile"] a[href*="/@"]') ||
                 document.querySelector('a[data-e2e="profile-icon"][href*="/@"]') ||
                 document.querySelector('a[href^="/@"]');
      if (!link) return '';
      var m = (link.getAttribute('href') || '').match(/\/@([^\/?#]+)/);
      var username = m ? m[1] : '';
      var container = link.parentElement || link;
      var img = link.querySelector('img') ||
                container.querySelector('img[src*="tiktokcdn"], img[src*="avt"]');
      var avatar = img ? (img.getAttribute('src') || '') : '';
      var nickname = img ? (img.getAttribute('alt') || '') : (link.textContent || '').trim();
      if (!username && !avatar) return '';
      return JSON.stringify({ username: username, nickname: nickname, avatar: avatar });
    })();
    """;

    /// <summary>
    /// Starts the profile sync and returns immediately. <paramref name="onFinished"/> runs
    /// on the UI thread when the sync ends (success, failure or timeout) and is where the
    /// caller should tear down the WebView.
    /// </summary>
    public static void StartInBackground(WebView webView, SessionService session, Action onFinished)
    {
        if (_running)
        {
            // Another sync is already using its own WebView; just release this one.
            onFinished();
            return;
        }

        _running = true;
        _ = RunAsync(webView, session, onFinished);
    }

    private static async Task RunAsync(WebView webView, SessionService session, Action onFinished)
    {
        try
        {
            var work = SyncWithRetriesAsync(webView, session);
            await Task.WhenAny(work, Task.Delay(OverallTimeout));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"TikTok profile sync failed: {ex.Message}");
        }
        finally
        {
            _running = false;
            try { onFinished(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Profile sync teardown failed: {ex.Message}"); }
            SessionState.NotifyChanged();
        }
    }

    private static async Task<bool> SyncWithRetriesAsync(WebView webView, SessionService session)
    {
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            if (webView.Handler == null)
                return false;

            try
            {
                var raw = await webView.EvaluateJavaScriptAsync(ReadProfileScript);
                var info = ParseInfo(raw);
                if (info != null)
                {
                    var photoPath = await DownloadAvatarAsync(info.Avatar);
                    var nickname = string.IsNullOrWhiteSpace(info.Nickname) ? info.Username : info.Nickname;
                    session.SaveTikTokProfile(nickname, info.Username, photoPath);
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"TikTok profile sync attempt {attempt + 1} failed: {ex.Message}");
            }

            await Task.Delay(RetryDelay);
        }

        return false;
    }

    private static TikTokProfileInfo? ParseInfo(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw == "null")
            return null;

        try
        {
            // EvaluateJavaScriptAsync returns the JS string JSON-encoded, so decode twice.
            var inner = JsonSerializer.Deserialize<string>(raw);
            if (string.IsNullOrWhiteSpace(inner))
                return null;

            var info = JsonSerializer.Deserialize<TikTokProfileInfo>(inner);
            if (info == null || (string.IsNullOrWhiteSpace(info.Username) && string.IsNullOrWhiteSpace(info.Avatar)))
                return null;
            return info;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<string?> DownloadAvatarAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            return null;

        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd(AppConstants.DesktopChromeUserAgent);
            var bytes = await http.GetByteArrayAsync(url);

            var path = System.IO.Path.Combine(FileSystem.AppDataDirectory, "tiktok_avatar.jpg");
            await System.IO.File.WriteAllBytesAsync(path, bytes);
            return path;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Avatar download failed: {ex.Message}");
            return null;
        }
    }

    [Preserve(AllMembers = true)]
    private sealed class TikTokProfileInfo
    {
        public string Username { get; set; } = string.Empty;
        public string Nickname { get; set; } = string.Empty;
        public string Avatar { get; set; } = string.Empty;
    }
}
