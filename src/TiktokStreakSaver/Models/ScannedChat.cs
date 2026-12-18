namespace TiktokStreakSaver.Models;

/// <summary>A chat found in the TikTok messages list, shown with a checkbox before it is saved.</summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public class ScannedChat
{
    public string Name { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public bool IsGroup { get; set; }
    public bool IsSelected { get; set; }

    public string TypeLabel => IsGroup
        ? "กลุ่ม"
        : string.IsNullOrWhiteSpace(Username)
            ? "ไม่พบชื่อผู้ใช้ (เพิ่มไม่ได้)"
            : $"@{Username}";
}
