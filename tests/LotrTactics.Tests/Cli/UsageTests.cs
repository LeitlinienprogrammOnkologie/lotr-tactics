using LotrTactics.Cli;

namespace LotrTactics.Tests.Cli;

public class UsageTests
{
    [Fact]
    public void NoArgumentsPrintsUsageAndSucceeds()
    {
        var (exit, output, error) = Run();

        Assert.Equal(0, exit);
        Assert.Contains("Usage: lotr-tactics", output, StringComparison.Ordinal);
        Assert.Empty(error);
    }

    [Theory]
    [InlineData("help")]
    [InlineData("--help")]
    [InlineData("-h")]
    public void HelpPrintsUsageAndSucceeds(string argument)
    {
        var (exit, output, error) = Run(argument);

        Assert.Equal(0, exit);
        Assert.Equal(Run().Output, output);
        Assert.Empty(error);
    }

    [Fact]
    public void AnUnknownCommandFailsWithUsageOnStandardError()
    {
        var (exit, output, error) = Run("conquer-gondor");

        Assert.NotEqual(0, exit);
        Assert.Empty(output);
        Assert.Contains("conquer-gondor", error, StringComparison.Ordinal);
        Assert.Contains("Usage: lotr-tactics", error, StringComparison.Ordinal);
    }

    private static (int Exit, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int exit = Program.Run(args, output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
