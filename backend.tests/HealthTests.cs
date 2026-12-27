namespace Lingo.Api.Tests;

public class HealthTests : ApiTest
{
    [Fact]
    public async Task Health_meldet_ok() =>
        Assert.Equal("Healthy", await Client.GetStringAsync("/api/health"));
}
