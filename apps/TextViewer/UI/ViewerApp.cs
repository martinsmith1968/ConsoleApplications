using Terminal.Gui.App;

namespace TextViewer.UI;

internal static class ViewerApp
{
    public static void Run(string path, bool lineNumbers, int tabWidth, string syntax, int line, int column)
    {
        using var app = Application.Create();
        app.Init();

        using var window = new ViewerWindow(app, path, lineNumbers, tabWidth, syntax, line, column);
        app.Run(window);
    }
}
