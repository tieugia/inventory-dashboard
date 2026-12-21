using System.Net;
using Inventory.Application.Vehicles.GetActionQueue;
using Inventory.IntegrationTests.Fixtures;

namespace Inventory.IntegrationTests.Vehicles;

public class ActionQueueTests : IntegrationTestBase
{
    private async Task<ActionQueueResponse> QueueAsync(string query = "")
    {
        var response = await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/action-queue{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadAsync<ActionQueueResponse>();
    }

    [Fact]
    public async Task Queue_holds_only_aging_vehicles_most_urgent_first()
    {
        var queue = await QueueAsync();

        // Of the seven vehicles in stock only the 200-, 120- and 91-day ones are past the 90-day line.
        Assert.Equal([Data.Age200, Data.Age120, Data.Age91], queue.Vehicles.Items.Select(vehicle => vehicle.Id));
        Assert.All(queue.Vehicles.Items, vehicle => Assert.True(vehicle.IsAging));
        Assert.Equal(
            queue.Vehicles.Items.Select(vehicle => vehicle.PriorityScore).OrderByDescending(score => score),
            queue.Vehicles.Items.Select(vehicle => vehicle.PriorityScore));
        Assert.Equal(new ActionQueueStageCounts(All: 3, NeedsAction: 3, Proposed: 0, Approved: 0), queue.Counts);
    }

    [Fact]
    public async Task Queue_is_paged_on_the_server_and_keeps_its_order_across_pages()
    {
        var first = await QueueAsync("?pageSize=2&page=1");
        var second = await QueueAsync("?pageSize=2&page=2");

        Assert.Equal(3, first.Vehicles.TotalItems);
        Assert.Equal(2, first.Vehicles.TotalPages);
        Assert.Equal([Data.Age200, Data.Age120], first.Vehicles.Items.Select(vehicle => vehicle.Id));
        Assert.Equal([Data.Age91], second.Vehicles.Items.Select(vehicle => vehicle.Id));
    }

    [Fact]
    public async Task Queue_stage_follows_the_open_action_of_each_vehicle()
    {
        var proposed = await App.Client("lan").PostJsonAsync($"/api/v1/vehicles/{Data.Age120}/actions", new { type = "wholesale" });
        Assert.Equal(HttpStatusCode.Created, proposed.StatusCode);

        var atProposed = await QueueAsync("?stage=proposed");
        Assert.Equal("proposed", atProposed.Stage);
        Assert.Equal([Data.Age120], atProposed.Vehicles.Items.Select(vehicle => vehicle.Id));
        // The counts cover every stage whichever one is asked for, so the tabs need no second request.
        Assert.Equal(new ActionQueueStageCounts(All: 3, NeedsAction: 2, Proposed: 1, Approved: 0), atProposed.Counts);

        var needsAction = await QueueAsync("?stage=needs_action");
        Assert.Equal([Data.Age200, Data.Age91], needsAction.Vehicles.Items.Select(vehicle => vehicle.Id));
        Assert.Empty((await QueueAsync("?stage=approved")).Vehicles.Items);
    }

    [Theory]
    [InlineData("?stage=done", "stage")]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=101", "pageSize")]
    public async Task Invalid_queue_requests_are_400(string query, string field)
    {
        var response = await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/action-queue{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadJsonAsync()).GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Queue_of_an_unknown_dealership_is_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await App.Client().GetAsync("/api/v1/dealerships/9999/action-queue")).StatusCode);
}
