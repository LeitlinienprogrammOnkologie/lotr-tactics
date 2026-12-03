using Xunit.Abstractions;
using Xunit.Sdk;

namespace LotrTactics.Tests.GeneratedWorlds;

/// <summary>
/// A report that someone asks for, and not a check: it is found only when the environment variable
/// <see cref="Variable"/> is 1, so the suite neither waits for it nor counts it as skipped.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
[XunitTestCaseDiscoverer("LotrTactics.Tests.GeneratedWorlds.ReportFactDiscoverer", "LotrTactics.Tests")]
public sealed class ReportFactAttribute : FactAttribute
{
    public const string Variable = "LOTR_TACTICS_REPORT";
}

/// <summary>Finds the tests of <see cref="ReportFactAttribute"/>. xUnit makes it by its name.</summary>
public sealed class ReportFactDiscoverer(IMessageSink diagnosticMessageSink) : IXunitTestCaseDiscoverer
{
    private readonly FactDiscoverer _facts = new(diagnosticMessageSink);

    public IEnumerable<IXunitTestCase> Discover(ITestFrameworkDiscoveryOptions discoveryOptions, ITestMethod testMethod, IAttributeInfo factAttribute) =>
        Environment.GetEnvironmentVariable(ReportFactAttribute.Variable) == "1" ? _facts.Discover(discoveryOptions, testMethod, factAttribute) : [];
}
