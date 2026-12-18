using Microsoft.Extensions.Logging;

namespace TiktokStreakSaver;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Kanit-Regular.ttf", "KanitRegular");
                fonts.AddFont("Kanit-Medium.ttf", "KanitMedium");
                fonts.AddFont("Kanit-SemiBold.ttf", "KanitSemiBold");
                fonts.AddFont("Kanit-Bold.ttf", "KanitBold");
            })
            .ConfigureMauiHandlers(handlers =>
            {
                handlers.AddHandler<Entry, Microsoft.Maui.Handlers.EntryHandler>();
                handlers.AddHandler<Editor, Microsoft.Maui.Handlers.EditorHandler>();

                Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
                {
                    handler.PlatformView.BackgroundTintList =
                        Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                });

                Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
                {
                    handler.PlatformView.BackgroundTintList =
                        Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
                });
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
