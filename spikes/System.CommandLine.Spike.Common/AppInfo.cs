using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace SystemCommandLine.Spike.Common;

/// <summary>
/// What the help output says about the app itself - its name, version, description and copyright.
/// </summary>
/// <remarks>
/// The same job as the <c>CommonCommandApp.Get*</c> methods, and needed for the same reason: the values come
/// off the assembly, and nothing in System.CommandLine reads them. Spectre is told them through
/// <c>SetApplicationName</c> / <c>SetApplicationVersion</c>; DotMake reads them itself.
/// </remarks>
public static partial class AppInfo
{
    /// <summary>The assembly the help and version output describe. The entry assembly, unless set otherwise.</summary>
    public static Assembly? DescribedAssembly { get; set; }

    private static Assembly? Described => DescribedAssembly ?? Assembly.GetEntryAssembly();

    /// <summary>The name of the app, as shown in the help and in usage text.</summary>
    public static string Name =>
        Described?.GetName().Name
        ?? Path.GetFileNameWithoutExtension(Environment.ProcessPath)
        ?? string.Empty;

    /// <summary>
    /// The version to show - the full <c>Version</c> the app was built with, without any "+commit" metadata.
    /// </summary>
    /// <remarks>
    /// System.CommandLine's own <c>--version</c> prints the informational version as it stands, metadata and
    /// all, which is why <see cref="AppVersionAction"/> replaces it.
    /// </remarks>
    public static string Version
    {
        get
        {
            var version = Described?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                          ?? Described?.GetName().Version?.ToString()
                          ?? string.Empty;

            var metadataIndex = version.IndexOf('+');

            return metadataIndex >= 0 ? version[..metadataIndex] : version;
        }
    }

    /// <summary>The description of the app, from the project's <c>Description</c>.</summary>
    public static string? Description =>
        Described?.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description;

    /// <summary>
    /// The copyright text, from the project's <c>Copyright</c>, with any <c>{Now:format}</c> token expanded.
    /// </summary>
    /// <remarks>
    /// The projects hold "Copyright © 2004-{Now:yyyy} Martin Smith", so the year is right without the file
    /// being edited. <c>CommonHelpProvider</c> does this expansion for the Spectre apps; DotMake has no
    /// equivalent and prints the token as it stands.
    /// </remarks>
    public static string? Copyright => ExpandNowTokens(Described?.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright);

    /// <summary>The first line of the help - "BannerText v4.1.0.0-dev - Print text banners in the console".</summary>
    public static string HeaderLine =>
        string.IsNullOrWhiteSpace(Description)
            ? $"{Name} v{Version}"
            : $"{Name} v{Version} - {Description}";

    private static string? ExpandNowTokens(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        return NowTokenRegex().Replace(text, match =>
            DateTime.Now.ToString(match.Groups["format"].Value, CultureInfo.CurrentCulture));
    }

    [GeneratedRegex(@"\{Now:(?<format>[^}]+)\}", RegexOptions.IgnoreCase)]
    private static partial Regex NowTokenRegex();
}
