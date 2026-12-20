using Terminal.Gui.App;
using TextViewer.Services;

namespace TextViewer.UI;

internal static class ViewerApp
{
    public static void Run(TextSource source, ViewerOptions options)
    {
        using var app = Application.Create();
        app.Init();

        using var window = new ViewerWindow(app, source, options);
        app.Run(window);
    }
}
