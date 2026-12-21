using System.Net;
using Inventory.Api.Http;
using Inventory.IntegrationTests.Fixtures;

namespace Inventory.IntegrationTests.Api;

public class ApiSurfaceTests : IntegrationTestBase
{
    [Theory]
    [InlineData("/health")]
    [InlineData("/swagger/index.html")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/metrics")]
    [InlineData("/api/v1/dealerships")]
    public async Task Operational_endpoints_respond(string path) =>
        Assert.Equal(HttpStatusCode.OK, (await App.Client().GetAsync(path)).StatusCode);

    [Fact]
    public async Task OpenAPI_contract_lists_every_resource()
    {
        var document = await (await App.Client().GetAsync("/openapi/v1.json")).ReadJsonAsync();
        var paths = document.GetProperty("paths").EnumerateObject().Select(path => path.Name).ToList();

        Assert.Contains("/api/v1/dealerships/{dealershipId}/vehicles", paths);
        Assert.Contains("/api/v1/dealerships/{dealershipId}/inventory-summary", paths);
        Assert.Contains("/api/v1/vehicles/{vehicleId}/actions", paths);
        Assert.Contains("/api/v1/actions/{actionId}", paths);
        Assert.Contains("/api/v1/actions/{actionId}/events", paths);
        Assert.Contains("/api/v1/events", paths);
    }

    [Fact]
    public async Task Errors_carry_a_trace_id_for_support()
    {
        var response = await App.Client().GetAsync("/api/v1/vehicles/999999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(response.Headers.Contains("X-Trace-Id"));
        Assert.Equal("vehicle_not_found", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Client_request_id_is_echoed_back()
    {
        var client = App.Client();
        client.DefaultRequestHeaders.Add("X-Request-Id", "abc-123");
        var response = await client.GetAsync("/api/v1/dealerships");
        Assert.Equal("abc-123", response.Headers.GetValues("X-Request-Id").Single());
    }

    [Fact]
    public async Task Overlong_X_User_is_rejected_as_401()
    {
        var client = App.Client(user: new string('x', 101));
        var response = await client.PostJsonAsync($"/api/v1/vehicles/{Data.Age91}/actions", new { type = "promotion" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("actor_required", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task OpenAPI_declares_the_X_User_scheme_for_swagger_authorize()
    {
        var document = await (await App.Client().GetAsync("/openapi/v1.json")).ReadJsonAsync();
        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("X-User");
        Assert.Equal("header", scheme.GetProperty("in").GetString());
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("\"3\"", 3)]
    [InlineData("W/\"3\"", 3)]
    [InlineData("3", 3)]
    [InlineData("\"abc\"", -1)]
    [InlineData("*", -1)]
    public void If_Match_parsing(string? header, int? expected) => Assert.Equal(expected, ETags.ParseIfMatch(header));
}
