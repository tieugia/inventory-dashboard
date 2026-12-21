using System.Net;
using System.Net.Http.Json;
using Inventory.Application.Actions;
using Inventory.Application.Actions.GetActionEffectiveness;
using Inventory.Application.Intake.RecordEvent;
using Inventory.Application.Vehicles.GetActionQueue;
using Inventory.Application.Vehicles.GetInventorySummary;
using Inventory.Domain.Intake;
using Inventory.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Inventory.IntegrationTests.Intake;

public class EventIntakeTests : IntegrationTestBase
{
    private const string NewVin = "NEWVIN00000000001";

    private Task<HttpResponseMessage> SendAsync(object body, string? key, string? user = "dms")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/events")
        {
            Content = JsonContent.Create(body, options: TestApp.Json),
        };
        if (key is not null)
            request.Headers.TryAddWithoutValidation("Idempotency-Key", key);

        return App.Client(user).SendAsync(request);
    }

    private async Task<string> VinOfAsync(int vehicleId) =>
        await App.InDbAsync(db => db.Vehicles.Where(v => v.Id == new VehicleId(vehicleId)).Select(v => v.Vin.Value).SingleAsync());

    private async Task<InventorySummaryResponse> SummaryAsync() =>
        await (await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/inventory-summary")).ReadAsync<InventorySummaryResponse>();

    private async Task<ActionQueueResponse> QueueAsync() =>
        await (await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/action-queue")).ReadAsync<ActionQueueResponse>();

    private object Received(string vin = NewVin, decimal listPrice = 44_000m) => new
    {
        type = "vehicle_received",
        vin,
        dealershipId = Data.DealerId,
        make = "Mazda",
        model = "CX-5",
        year = 2026,
        stockedOn = TestApp.Today.AddDays(-3),
        costPrice = 40_000m,
        listPrice,
    };

    [Fact]
    public async Task A_sale_takes_the_vehicle_out_of_the_queue_and_the_summary_and_closes_its_open_action()
    {
        var proposed = await (await App.Client("lan").PostJsonAsync(
            $"/api/v1/vehicles/{Data.Age200}/actions", new { type = "wholesale" })).ReadAsync<ActionResponse>();
        var before = await SummaryAsync();
        Assert.Contains(Data.Age200, (await QueueAsync()).Vehicles.Items.Select(vehicle => vehicle.Id));

        var response = await SendAsync(new { type = "vehicle_sold", vin = await VinOfAsync(Data.Age200) }, "sale-1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("false", response.Headers.GetValues("Idempotent-Replayed").Single());
        var applied = await response.ReadAsync<EventResponse>();
        Assert.Equal(new EventResponse(InventoryEventType.VehicleSold, Data.Age200, proposed.Id, TestApp.Now, Replayed: false), applied);

        var after = await SummaryAsync();
        Assert.Equal(before.UnitsInStock - 1, after.UnitsInStock);
        Assert.Equal(before.AgingUnits - 1, after.AgingUnits);
        Assert.Equal(before.StockValueAtCost - 50_000m, after.StockValueAtCost);
        Assert.True(after.DailyCost < before.DailyCost);
        Assert.DoesNotContain(Data.Age200, (await QueueAsync()).Vehicles.Items.Select(vehicle => vehicle.Id));

        var vehicle = await (await App.Client().GetAsync($"/api/v1/vehicles/{Data.Age200}")).ReadJsonAsync();
        Assert.Equal("sold", vehicle.GetProperty("vehicle").GetProperty("status").GetString());

        var closed = await (await App.Client().GetAsync($"/api/v1/actions/{proposed.Id}")).ReadAsync<ActionResponse>();
        Assert.Equal(ActionStatus.Cancelled, closed.Status);
        var events = await (await App.Client().GetAsync($"/api/v1/actions/{proposed.Id}/events")).ReadAsync<List<ActionEventResponse>>();
        Assert.Equal("dms", events[^1].Actor);
        Assert.Equal($"Vehicle sold on {TestApp.Today:yyyy-MM-dd}.", events[^1].Note);
    }

    [Fact]
    public async Task A_received_vehicle_joins_the_stock_of_its_dealership()
    {
        var before = await SummaryAsync();

        var response = await SendAsync(Received(), "receive-1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var applied = await response.ReadAsync<EventResponse>();
        Assert.Equal(InventoryEventType.VehicleReceived, applied.Type);
        Assert.True(applied.VehicleId > 0);
        Assert.Null(applied.ClosedActionId);

        var after = await SummaryAsync();
        Assert.Equal(before.UnitsInStock + 1, after.UnitsInStock);
        Assert.Equal(before.StockValueAtCost + 40_000m, after.StockValueAtCost);

        var vehicle = await (await App.Client().GetAsync($"/api/v1/vehicles/{applied.VehicleId}")).ReadJsonAsync();
        Assert.Equal(NewVin, vehicle.GetProperty("vehicle").GetProperty("vin").GetString());
        Assert.Equal(3, vehicle.GetProperty("vehicle").GetProperty("ageDays").GetInt32());
    }

    [Fact]
    public async Task A_retry_with_the_same_key_is_answered_from_the_first_outcome_and_applied_once()
    {
        var first = await (await SendAsync(Received(), "receive-retry")).ReadAsync<EventResponse>();

        var retry = await SendAsync(Received(), "receive-retry");

        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Equal("true", retry.Headers.GetValues("Idempotent-Replayed").Single());
        Assert.Equal(first with { Replayed = true }, await retry.ReadAsync<EventResponse>());
        Assert.Equal(1, await App.InDbAsync(db => db.Vehicles.CountAsync(v => v.Vin == Vin.From(NewVin))));
        Assert.Equal(1, await App.InDbAsync(db => db.ProcessedEvents.CountAsync()));
    }

    [Fact]
    public async Task A_key_reused_for_a_different_event_is_rejected()
    {
        await SendAsync(Received(), "receive-2");

        var response = await SendAsync(Received(listPrice: 45_000m), "receive-2");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("idempotency_key_reused", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_vehicle_cannot_be_sold_twice_or_received_twice()
    {
        var soldVin = await VinOfAsync(Data.Sold);
        var soldAgain = await SendAsync(new { type = "vehicle_sold", vin = soldVin }, "sale-2");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, soldAgain.StatusCode);
        Assert.Equal("vehicle_not_in_stock", (await soldAgain.ReadJsonAsync()).GetProperty("code").GetString());

        var receivedAgain = await SendAsync(Received(vin: soldVin), "receive-3");
        Assert.Equal(HttpStatusCode.Conflict, receivedAgain.StatusCode);
        Assert.Equal("vin_already_exists", (await receivedAgain.ReadJsonAsync()).GetProperty("code").GetString());

        // A rejected event leaves no ledger row, so the sender can fix it and send the same key again.
        Assert.Equal(0, await App.InDbAsync(db => db.ProcessedEvents.CountAsync()));
    }

    [Fact]
    public async Task Events_need_a_caller_a_key_and_a_complete_body()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(Received(), "k", user: null)).StatusCode);

        var noKey = await SendAsync(Received(), key: null);
        Assert.Equal(HttpStatusCode.BadRequest, noKey.StatusCode);
        Assert.True((await noKey.ReadJsonAsync()).GetProperty("errors").TryGetProperty("idempotencyKey", out _));

        var incomplete = await SendAsync(new { type = "vehicle_received", vin = "SHORT" }, "k");
        Assert.Equal(HttpStatusCode.BadRequest, incomplete.StatusCode);
        var errors = (await incomplete.ReadJsonAsync()).GetProperty("errors");
        foreach (var field in new[] { "vin", "dealershipId", "make", "model", "year", "costPrice", "listPrice" })
            Assert.True(errors.TryGetProperty(field, out _), $"Expected an error for {field}.");

        var unknownVin = await SendAsync(new { type = "vehicle_sold", vin = "UNKNOWNVIN0000001" }, "k");
        Assert.Equal(HttpStatusCode.NotFound, unknownVin.StatusCode);

        var future = await SendAsync(
            new { type = "vehicle_sold", vin = await VinOfAsync(Data.Age91), soldOn = TestApp.Today.AddDays(1) }, "k");
        Assert.Equal(HttpStatusCode.BadRequest, future.StatusCode);
    }

    [Fact]
    public async Task Effectiveness_shows_how_often_the_suggestion_is_taken_and_how_soon_a_done_action_sells()
    {
        // The system suggests a price cut for the 91-day Ranger: one manager follows it, it is approved, done, and sold.
        var followed = await (await App.Client("lan").PostJsonAsync(
            $"/api/v1/vehicles/{Data.Age91}/actions", new { type = "price_reduction", targetPrice = 32_000m })).ReadAsync<ActionResponse>();
        await App.Client("minh").PatchJsonAsync($"/api/v1/actions/{followed.Id}", new { status = "approved" }, "\"1\"");
        await App.Client("minh").PatchJsonAsync($"/api/v1/actions/{followed.Id}", new { status = "done" }, "\"2\"");
        await SendAsync(new { type = "vehicle_sold", vin = await VinOfAsync(Data.Age91) }, "sale-after-cut");

        // For the 120-day X3 the system suggests a transfer; the manager wholesales instead.
        await App.Client("lan").PostJsonAsync($"/api/v1/vehicles/{Data.Age120}/actions", new { type = "wholesale" });

        var response = await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/action-effectiveness");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var effectiveness = await response.ReadAsync<ActionEffectivenessResponse>();
        Assert.Equal(InventoryPolicy.Default.Version, effectiveness.PolicyVersion);
        Assert.Equal(new SuggestionAdherence(WithSuggestion: 2, Followed: 1, FollowRate: 0.5m), effectiveness.Suggestions);
        Assert.Equal(
            new ActionTypeEffectiveness(ActionType.PriceReduction, Logged: 1, Open: 0, Done: 1, Cancelled: 0, SoldAfterDone: 1, AverageDaysToSale: 0m),
            effectiveness.ByType.Single(row => row.Type == ActionType.PriceReduction));
        Assert.Equal(1, effectiveness.ByType.Single(row => row.Type == ActionType.Wholesale).Open);

        Assert.Equal(HttpStatusCode.NotFound, (await App.Client().GetAsync("/api/v1/dealerships/9999/action-effectiveness")).StatusCode);
    }
}
