using System.Net;
using System.Net.Http;
using System.Text;
using Core.Models;
using Infra;

namespace Tests;

public class GenshinApiClientTests
{
    [Fact]
    public async Task GetCharacterAsync_MapsApiResponseToDomainModel()
    {
        var json = """
        {
          "name": "Amber",
          "description": "Outrider of the Knights of Favonius.",
          "vision": "Pyro",
          "weapon": "Bow",
          "nation": "Mondstadt",
          "rarity": 4,
          "skillTalents": [
            {
              "name": "Explosive Puppet",
              "description": "Throws a puppet."
            }
          ]
        }
        """;

        using var client = CreateClient(json);
        var api = new GenshinApiClient(client);

        Character result = await api.GetCharacterAsync("amber");

        Assert.Equal("Amber", result.Name);
        Assert.Equal("Pyro", result.Vision);
        Assert.Equal("Bow", result.WeaponType);
        Assert.Equal(4, result.Rarity);
        Assert.Equal(1700, result.Health);
        Assert.Single(result.Abilities);
        Assert.Equal("Explosive Puppet", result.Abilities[0].Name);
    }

    [Fact]
    public async Task GetCharacterAsync_FallsBackToSecondHostAfter502()
    {
        var json = """
        {
          "name": "Amber",
          "description": "Outrider.",
          "vision": "Pyro",
          "weapon": "Bow",
          "nation": "Mondstadt",
          "rarity": 4,
          "skillTalents": []
        }
        """;

        var handler = new FallbackHandler(json);
        using var client = new HttpClient(handler);
        var api = new GenshinApiClient(client);

        var result = await api.GetCharacterAsync("amber");

        Assert.Equal("Amber", result.Name);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task GetCharacterAsync_ThrowsLastHttpErrorWhenAllHostsFail()
    {
        var handler = new FallbackHandler("{}", HttpStatusCode.BadGateway, HttpStatusCode.ServiceUnavailable);
        using var client = new HttpClient(handler);
        var api = new GenshinApiClient(client);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => api.GetCharacterAsync("amber"));

        Assert.Contains("503", exception.Message);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task GetItemAsync_MapsApiResponseToDomainModel()
    {
        var json = """
        {
          "name": "Aquila Favonia",
          "description": "A sword with a bright crest.",
          "type": "Sword",
          "rarity": 5
        }
        """;

        using var client = CreateClient(json);
        var api = new GenshinApiClient(client);

        var result = await api.GetItemAsync("aquila-favonia");

        Assert.Equal("Aquila Favonia", result.Name);
        Assert.Equal("Sword", result.Type);
        Assert.Equal(5, result.Rarity);
        Assert.Equal(100, result.Power);
    }

    private static HttpClient CreateClient(string response)
    {
        var handler = new FakeHandler(response);
        return new HttpClient(handler)
        {
            BaseAddress = new Uri("https://test.local/")
        };
    }

    private sealed class FallbackHandler : HttpMessageHandler
    {
        private readonly string _successResponse;
        private readonly HttpStatusCode _firstStatus;
        private readonly HttpStatusCode _secondStatus;
        public int RequestCount { get; private set; }

        public FallbackHandler(
            string successResponse,
            HttpStatusCode firstStatus = HttpStatusCode.BadGateway,
            HttpStatusCode secondStatus = HttpStatusCode.OK)
        {
            _successResponse = successResponse;
            _firstStatus = firstStatus;
            _secondStatus = secondStatus;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            var status = RequestCount == 1 ? _firstStatus : _secondStatus;
            var response = new HttpResponseMessage(status);
            if (status == HttpStatusCode.OK)
                response.Content = new StringContent(
                    _successResponse, Encoding.UTF8, "application/json");
            return Task.FromResult(response);
        }
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly string _response;

        public FakeHandler(string response) => _response = response;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_response, Encoding.UTF8, "application/json")
            });
        }
    }
}
