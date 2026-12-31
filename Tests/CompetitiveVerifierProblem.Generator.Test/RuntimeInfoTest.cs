using CompetitiveVerifier.Core;
using System.Reflection;
using System.Threading.Tasks;

namespace CompetitiveVerifierProblem.Generator.Test;

public class RuntimeInfoTest
{
    private class FakeAssembly(string location) : Assembly
    {
        public override string Location => location;
    }

    // The command is split by Python's shlex.split, where unquoted '\' and spaces are special.
    [Test]
    [Arguments("/home/mine/app.dll", "dotnet /home/mine/app.dll")]
    [Arguments("/home/my dir/app.dll", "dotnet \"/home/my dir/app.dll\"")]
    [Arguments("/home/it's/app.dll", "dotnet \"/home/it's/app.dll\"")]
    [Arguments(@"C:\work\app.dll", @"dotnet ""C:\\work\\app.dll""")]
    public async Task Dll(string location, string expected)
    {
        var info = new RuntimeInfo(new FakeAssembly(location), "/usr/bin/dotnet");

        await Assert.That(info.Command).IsEqualTo(expected);
        await Assert.That(info.IsNative).IsFalse();
    }

    [Test]
    [Arguments("/home/mine/app", "/home/mine/app")]
    [Arguments("/home/my dir/app", "\"/home/my dir/app\"")]
    public async Task Native(string processPath, string expected)
    {
        var info = new RuntimeInfo(new FakeAssembly(""), processPath);

        await Assert.That(info.Command).IsEqualTo(expected);
        await Assert.That(info.IsNative).IsTrue();
    }
}
