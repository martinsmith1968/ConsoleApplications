using System.Globalization;
using System.Text.RegularExpressions;

namespace BackgroundTimer.Services;

/// <summary>Turns a timer into text, using a format string with placeholders.</summary>
/// <remarks>
/// The placeholders are <c>{name}</c>, <c>{action}</c> (what has just happened to it), <c>{state}</c>, and the elapsed time as
/// <c>{days}</c> <c>{hours}</c> <c>{minutes}</c> <c>{seconds}</c>. When the elapsed time is short, the units that are nothing
/// are left out of the start of the text ("0 days, 0 hours, 5 minutes, 3 seconds" becomes "5 minutes, 3 seconds"). The start time
/// is given as the usual <c>%</c> codes (<c>%Y-%m-%d %H:%M:%S</c> - see <see cref="FormatTime"/>).
/// </remarks>
public static partial class TimerFormatter
{
    public const string DefaultElapsedFormat = "{days} days, {hours} hours, {minutes} minutes, {seconds} seconds";

    /// <summary>The default for a command that says what it has just done to the timer.</summary>
    public const string DefaultActionFormat = "{name}: {action} - " + DefaultElapsedFormat;

    /// <summary>The default for a command that shows how a timer is getting on.</summary>
    public const string DefaultStateFormat = "{name}: {state} - " + DefaultElapsedFormat;

    public const string DefaultStartFormat = "%Y-%m-%d %H:%M:%S";

    public static string Format(TimerEntry timer, string format, string action, DateTimeOffset now)
    {
        // The time codes first, and the name last, so that a name with a % or a { in it is left as it is
        var text = FormatTime(timer.Started.ToLocalTime(), format);

        text = FormatElapsed(timer.GetElapsed(now), text);

        // In one go, so that a name that contains "{state}" isn't filled in again
        return Placeholder().Replace(text, match => match.Value switch
        {
            "{name}" => timer.Name,
            "{action}" => action,
            _ => timer.State.ToString(),
        });
    }

    [GeneratedRegex(@"\{(name|action|state)\}")]
    private static partial Regex Placeholder();

    public static string FormatElapsed(TimeSpan elapsed, string format)
    {
        var text = format
            .Replace("{days}", ((int)elapsed.TotalDays).ToString(CultureInfo.InvariantCulture))
            .Replace("{hours}", elapsed.Hours.ToString(CultureInfo.InvariantCulture))
            .Replace("{minutes}", elapsed.Minutes.ToString(CultureInfo.InvariantCulture))
            .Replace("{seconds}", elapsed.Seconds.ToString(CultureInfo.InvariantCulture));

        return text
            .Replace("0 days, 0 hours, 0 minutes, ", string.Empty)
            .Replace("0 days, 0 hours, ", string.Empty)
            .Replace("0 days, ", string.Empty);
    }

    /// <summary>
    /// Replaces the <c>strftime</c> style codes in <paramref name="format"/>: <c>%Y</c> <c>%y</c> <c>%m</c> <c>%d</c> <c>%H</c>
    /// <c>%I</c> <c>%M</c> <c>%S</c> <c>%p</c> <c>%b</c> <c>%B</c> <c>%a</c> <c>%A</c> <c>%j</c> <c>%F</c> <c>%T</c> and <c>%%</c>.
    /// Any other <c>%</c> is left as it is.
    /// </summary>
    public static string FormatTime(DateTimeOffset time, string format)
    {
        var culture = CultureInfo.InvariantCulture;
        var result = new System.Text.StringBuilder();

        for (var i = 0; i < format.Length; i++)
        {
            if (format[i] != '%' || i + 1 >= format.Length)
            {
                result.Append(format[i]);
                continue;
            }

            var code = format[i + 1];
            var replacement = code switch
            {
                'Y' => time.ToString("yyyy", culture),
                'y' => time.ToString("yy", culture),
                'm' => time.ToString("MM", culture),
                'd' => time.ToString("dd", culture),
                'H' => time.ToString("HH", culture),
                'I' => time.ToString("hh", culture),
                'M' => time.ToString("mm", culture),
                'S' => time.ToString("ss", culture),
                'p' => time.Hour < 12 ? "AM" : "PM",
                'b' => time.ToString("MMM", culture),
                'B' => time.ToString("MMMM", culture),
                'a' => time.ToString("ddd", culture),
                'A' => time.ToString("dddd", culture),
                'j' => time.DayOfYear.ToString("000", culture),
                'F' => time.ToString("yyyy-MM-dd", culture),
                'T' => time.ToString("HH:mm:ss", culture),
                '%' => "%",
                _ => null,
            };

            if (replacement is null)
            {
                result.Append('%');
                continue;
            }

            result.Append(replacement);
            i++;
        }

        return result.ToString();
    }
}
