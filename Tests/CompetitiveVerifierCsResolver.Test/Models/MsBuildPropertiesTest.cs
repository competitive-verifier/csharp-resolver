using CompetitiveVerifierCsResolver.Models;

namespace CompetitiveVerifierCsResolver;

public class MsBuildPropertiesTest
{
    [Test]
    public async Task Parse()
    {
        var result = MsBuildProperties.Parse(["WarningLevel=2;Configuration=Release;", " A=b=c ", "Empty=", "WarningLevel=3"]);

        await Assert.That(result).IsEquivalentTo(new Dictionary<string, string>
        {
            { "WarningLevel", "3" },
            { "Configuration", "Release" },
            { "A", "b=c" },
            { "Empty", "" },
        });
    }

    [Test]
    [Arguments("Configuration")]
    [Arguments("=Release")]
    public async Task Invalid(string token)
    {
        await Assert.That(() => MsBuildProperties.Parse([token])).Throws<FormatException>();
    }
}
