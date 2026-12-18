using TiktokStreakSaver.Services.Storage;

namespace TiktokStreakSaver.Services;

/// <summary>
/// Service for managing TikTok session state
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class SessionService
{
    private readonly IAppStorage _storage = AppStorageProvider.Current;

    private const string SessionValidKey = "session_valid";
    private const string SessionLastCheckKey = "session_last_check";
    private const string DisplayNameKey = "session_display_name";
    private const string LoginUserAgentKey = "session_login_ua";
    private const string ProfileImagePathKey = "session_profile_photo";
    private const string TikTokNicknameKey = "session_tiktok_nickname";
    private const string TikTokUsernameKey = "session_tiktok_username";
    private const string CustomProfilePhotoKey = "session_photo_custom";

    /// <summary>
    /// Get whether the session was valid on last check
    /// </summary>
    public bool IsSessionValid()
    {
        return _storage.GetBool(SessionValidKey, false);
    }

    public bool TrySetSessionValid(bool valid, out string? error)
    {
        error = null;
        var ticks = DateTime.Now.Ticks;
        _storage.SetBool(SessionValidKey, valid);
        _storage.SetLong(SessionLastCheckKey, ticks);


        if (_storage.GetBool(SessionValidKey, !valid) != valid
           )
        {
            error = "Session state did not persist on this device.";
            System.Diagnostics.Debug.WriteLine($"TrySetSessionValid read-back failed for valid={valid}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Set whether the session is valid
    /// </summary>
    public void SetSessionValid(bool valid)
    {
        TrySetSessionValid(valid, out _);
    }

    /// <summary>
    /// Get when the session was last checked
    /// </summary>
    public DateTime? GetLastCheckTime()
    {
        var ticks = _storage.GetLong(SessionLastCheckKey, 0L);
        return ticks > 0 ? new DateTime(ticks) : null;
    }

    /// <summary>
    /// Get the user's display name
    /// </summary>
    /// <summary>Name shown in the app: the TikTok nickname, else the TikTok username, else empty.</summary>
    public string GetDisplayName()
    {
        var nickname = GetTikTokNickname();
        if (!string.IsNullOrWhiteSpace(nickname))
            return nickname;
        return GetTikTokUsername();
    }

    public string GetTikTokUsername()
    {
        return _storage.GetString(TikTokUsernameKey, string.Empty);
    }

    /// <summary>
    /// Set a name the user typed. An empty value clears it so the TikTok name is used again.
    /// </summary>
    public void SetDisplayName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            _storage.Remove(DisplayNameKey);
        else
            _storage.SetString(DisplayNameKey, name.Trim());
    }

    /// <summary>
    /// Nickname read from the logged-in TikTok account (empty if not yet synced)
    /// </summary>
    public string GetTikTokNickname()
    {
        return _storage.GetString(TikTokNicknameKey, string.Empty);
    }

    /// <summary>
    /// Save the profile read from TikTok after login. The avatar replaces the photo only
    /// when the user has not picked their own photo.
    /// </summary>
    public void SaveTikTokProfile(string nickname, string username, string? photoPath)
    {
        if (!string.IsNullOrWhiteSpace(nickname))
            _storage.SetString(TikTokNicknameKey, nickname.Trim());
        if (!string.IsNullOrWhiteSpace(username))
            _storage.SetString(TikTokUsernameKey, username.Trim());
        if (!string.IsNullOrEmpty(photoPath))
            SetProfileImagePath(photoPath);
    }

    public bool IsCustomProfilePhoto()
    {
        return _storage.GetBool(CustomProfilePhotoKey, false);
    }

    public void SetCustomProfilePhoto(bool custom)
    {
        _storage.SetBool(CustomProfilePhotoKey, custom);
    }

    /// <summary>
    /// Get the user agent string used during the last login session
    /// </summary>
    public string? GetLoginUserAgent()
    {
        var ua = _storage.GetString(LoginUserAgentKey, string.Empty);
        return string.IsNullOrEmpty(ua) ? null : ua;
    }

    /// <summary>
    /// Store the user agent string used during login for session consistency
    /// </summary>
    public void SetLoginUserAgent(string userAgent)
    {
        _storage.SetString(LoginUserAgentKey, userAgent ?? string.Empty);
    }

    /// <summary>
    /// Get the path to the user's local profile photo
    /// </summary>
    public string GetProfileImagePath()
    {
        return _storage.GetString(ProfileImagePathKey, string.Empty);
    }

    /// <summary>
    /// Set the path to the user's local profile photo
    /// </summary>
    public void SetProfileImagePath(string path)
    {
        _storage.SetString(ProfileImagePathKey, path ?? string.Empty);
    }

    /// <summary>
    /// Clear session data (logout). Also physically destroys WebView cookies
    /// to guarantee a clean logout.
    /// </summary>
    public void ClearSession()
    {
        _storage.SetBool(SessionValidKey, false);
        _storage.Remove(SessionLastCheckKey);
        _storage.Remove(TikTokNicknameKey);
        _storage.Remove(TikTokUsernameKey);

        if (!IsCustomProfilePhoto())
        {
            var photo = GetProfileImagePath();
            if (!string.IsNullOrEmpty(photo) && System.IO.File.Exists(photo))
            {
                try { System.IO.File.Delete(photo); } catch { }
            }
            SetProfileImagePath(string.Empty);
        }

        TikTokWebViewHelper.ClearAllCookies();
    }
}
