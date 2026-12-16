using ConsoleApplications.Tests.Common;

namespace TextViewer.Tests;

public partial class OutputTests : BaseOutputTest
{
    public OutputTests() : base(typeof(Program))
    {
        // Nothing is piped in unless a test says so - and the real standard input is never read
        ResetStandardInput();
    }
}
