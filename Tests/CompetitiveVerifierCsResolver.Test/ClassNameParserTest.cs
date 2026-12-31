using CompetitiveVerifierResolverTestLogger;

namespace CompetitiveVerifierCsResolver;

public class ClassNameParserTest
{
    [Test]
    [Arguments("Ns.Plain.M", "Ns.Plain")]
    [Arguments("Ns.Plain+Inner.M", "Ns.Plain+Inner")]
    [Arguments("Ns.Plain.P(\"q.r(\")", "Ns.Plain")]
    [Arguments("Ns.Fixture(1).M", "Ns.Fixture")]
    [Arguments("Ns.Fixture(2).P(1.5d,\"a.b)(\\\"c\")", "Ns.Fixture")]
    [Arguments("Ns.Str(\"x.y(z\").M", "Ns.Str")]
    [Arguments("Ns.Chr(')').M", "Ns.Chr")]
    [Arguments("NoDot", "NoDot")]
    public async Task FromFullyQualifiedName(string fullyQualifiedName, string expected)
    {
        await Assert.That(ClassNameParser.FromFullyQualifiedName(fullyQualifiedName)).IsEqualTo(expected);
    }
}
