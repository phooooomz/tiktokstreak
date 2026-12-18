using Microsoft.Maui.ApplicationModel;

namespace TiktokStreakSaver;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public partial class AboutPopupPage : ContentPage
{
    private const string OriginalProjectUrl = "https://github.com/Jon2G/TiktokStreakSaver";
    private const string RebuildProjectUrl = "https://github.com/phooooomz/tiktokstreak";

    public AboutPopupPage(string title, string version)
    {
        InitializeComponent();
        HeaderTitle.Text = title;
        VersionLabel.Text = $"v{version}";
    }

    private async void OnOpenOriginalClicked(object? sender, EventArgs e)
    {
        await Launcher.Default.OpenAsync(new Uri(OriginalProjectUrl));
    }

    private async void OnOpenRebuildClicked(object? sender, EventArgs e)
    {
        await Launcher.Default.OpenAsync(new Uri(RebuildProjectUrl));
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
