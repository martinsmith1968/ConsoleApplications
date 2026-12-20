using ConsoleApplications.Common.Attributes;

namespace Toaster.Configuration;

public enum TextAlignmentType
{
    Left = 0,
    Right,
    [AlternateSpelling("Center")]
    Centre,
}
