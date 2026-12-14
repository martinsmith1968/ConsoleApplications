using ConsoleApplications.Common.Attributes;

namespace FigLetText.Configuration;

public enum TextAlignmentType
{
    Left = 0,
    Right,
    [AlternateSpelling("Center")]
    Centre,
}
