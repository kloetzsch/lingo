using System.Net;
using System.Net.Http.Json;

namespace Lingo.Api.Tests;

public class PracticeEndpointTests : ApiTest
{
    private record UnitDto(string? Title, UnitSentenceDto[] Sentences);

    private record UnitSentenceDto(int Id, string Source, bool IsNew);

    [Fact]
    public async Task Ohne_Lektionen_leer() => Assert.Empty((await Unit("")).Sentences);

    [Fact]
    public async Task Unbekannte_Ids()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/units?lessonId=99")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/sentences/99/tiles")).StatusCode);
    }

    private async Task<UnitDto> Unit(string query) =>
        (await Client.GetFromJsonAsync<UnitDto>("/api/units" + query))!;
}
