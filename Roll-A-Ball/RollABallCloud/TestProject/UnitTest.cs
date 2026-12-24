using Microsoft.Extensions.Logging.Abstractions;
using RollABallCloud;

namespace TestProject;

public class Tests
{
    [Test]
    public void TestHelloWorld()
    {
        var module = new PlayerDataService(NullLogger<PlayerDataService>.Instance);
        var helloAnon = module.Hello("Anon");
        Assert.That(helloAnon, Is.Not.Null);
        Assert.That(helloAnon, Is.EqualTo("Hello, Anon!"));
    }
}
