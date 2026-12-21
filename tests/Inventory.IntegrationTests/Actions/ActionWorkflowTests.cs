using System.Net;
using System.Text;
using System.Text.Json;
using Inventory.Application.Abstractions.Persistence;
using Inventory.Application.Actions;
using Inventory.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Actions;

public class ActionWorkflowTests : IntegrationTestBase
{
    private async Task<(HttpResponseMessage Response, ActionResponse? Action)> ProposeAsync(
        int vehicleId, object body, string? user = "lan")
    {
        var response = await App.Client(user).PostJsonAsync($"/api/v1/vehicles/{vehicleId}/actions", body);
        return (response, response.IsSuccessStatusCode ? await response.ReadAsync<ActionResponse>() : null);
    }

    private Task<HttpResponseMessage> PatchAsync(long actionId, object body, string? ifMatch, string user = "minh") =>
        App.Client(user).PatchJsonAsync($"/api/v1/actions/{actionId}", body, ifMatch);

    private static async Task<JsonElement> AssertProblemAsync(
        HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.ReadJsonAsync();
        Assert.Equal(code, body.GetProperty("code").GetString());
        return body;
    }

    [Fact]
    public async Task Creating_an_action_for_an_aging_vehicle_persists_it_with_an_etag_and_audit_event()
    {
        var (response, action) = await ProposeAsync(Data.Age91, new { type = "wholesale", note = "Auction on Thursday" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/v1/actions/{action!.Id}", response.Headers.Location?.ToString());
        Assert.Equal("\"1\"", response.Headers.ETag?.Tag);
        Assert.Equal(ActionStatus.Proposed, action.Status);
        Assert.Equal("lan", action.CreatedBy);
        Assert.Equal([ActionStatus.Approved, ActionStatus.Cancelled], action.AllowedNextStatuses);

        var fetched = await (await App.Client().GetAsync($"/api/v1/actions/{action.Id}")).ReadAsync<ActionResponse>();
        Assert.Equal(action, fetched with { AllowedNextStatuses = action.AllowedNextStatuses });

        var events = await (await App.Client().GetAsync($"/api/v1/actions/{action.Id}/events")).ReadAsync<List<ActionEventResponse>>();
        var firstEvent = Assert.Single(events);
        Assert.Null(firstEvent.FromStatus);
        Assert.Equal(ActionStatus.Proposed, firstEvent.ToStatus);
        Assert.Equal(TestApp.Now, firstEvent.At);

        var vehicleList = await (await App.Client().GetAsync($"/api/v1/dealerships/{Data.DealerId}/vehicles?aging=true")).ReadJsonAsync();
        Assert.Contains(vehicleList.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("id").GetInt32() == Data.Age91
                    && item.GetProperty("openAction").GetProperty("id").GetInt64() == action.Id);
    }

    [Fact]
    public async Task Vehicle_at_exactly_the_threshold_is_not_aging_so_the_action_is_422()
    {
        var (response, _) = await ProposeAsync(Data.Age90, new { type = "promotion" });
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "vehicle_not_aging");
    }

    [Fact]
    public async Task Sold_vehicle_cannot_get_an_action()
    {
        var (response, _) = await ProposeAsync(Data.Sold, new { type = "promotion" });
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "vehicle_not_in_stock");
    }

    [Fact]
    public async Task Writes_without_X_User_are_401()
    {
        var (response, _) = await ProposeAsync(Data.Age91, new { type = "promotion" }, user: null);
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "actor_required");
    }

    [Theory]
    [InlineData("""{ "note": "no type" }""", "type")]
    [InlineData("""{ "type": "price_reduction" }""", "targetPrice")]
    [InlineData("""{ "type": "price_reduction", "targetPrice": 40000 }""", "targetPrice")] // above list price
    [InlineData("""{ "type": "promotion", "targetDealershipId": 2 }""", "targetDealershipId")]
    [InlineData("""{ "type": "transfer" }""", "targetDealershipId")] // a transfer needs a destination
    public async Task Invalid_bodies_are_400(string json, string field)
    {
        var client = App.Client();
        var response = await client.PostAsync($"/api/v1/vehicles/{Data.Age91}/actions",
            new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadJsonAsync()).GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task Only_one_open_action_per_vehicle_but_a_new_one_is_allowed_after_cancelling()
    {
        var (_, first) = await ProposeAsync(Data.Age120, new { type = "promotion" });

        var (secondResponse, _) = await ProposeAsync(Data.Age120, new { type = "wholesale" });
        var problem = await AssertProblemAsync(secondResponse, HttpStatusCode.Conflict, "open_action_exists");
        Assert.Equal(first!.Id, problem.GetProperty("openActionId").GetInt64());

        Assert.Equal(HttpStatusCode.OK, (await PatchAsync(first.Id, new { status = "cancelled", note = "No budget" }, "\"1\"")).StatusCode);

        var (thirdResponse, _) = await ProposeAsync(Data.Age120, new { type = "wholesale" });
        Assert.Equal(HttpStatusCode.Created, thirdResponse.StatusCode);
    }

    [Fact]
    public async Task Full_workflow_records_every_step_and_completing_a_price_reduction_reprices_the_car()
    {
        var (_, action) = await ProposeAsync(Data.Age91, new { type = "price_reduction", targetPrice = 31_500, note = "Drop 4.5%" });

        var approveResponse = await PatchAsync(action!.Id, new { status = "approved", note = "Go" }, "\"1\"", user: "minh");
        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);
        Assert.Equal("\"2\"", approveResponse.Headers.ETag?.Tag);

        var doneResponse = await PatchAsync(action.Id, new { status = "done" }, "\"2\"", user: "an");
        var finished = await doneResponse.ReadAsync<ActionResponse>();
        Assert.Equal(ActionStatus.Done, finished.Status);
        Assert.Equal(3, finished.Version);
        Assert.Empty(finished.AllowedNextStatuses);

        var events = await (await App.Client().GetAsync($"/api/v1/actions/{action.Id}/events")).ReadAsync<List<ActionEventResponse>>();
        Assert.Equal(
            [(null, ActionStatus.Proposed, "lan"), (ActionStatus.Proposed, ActionStatus.Approved, "minh"), (ActionStatus.Approved, ActionStatus.Done, "an")],
            events.Select(auditEvent => (auditEvent.FromStatus, auditEvent.ToStatus, auditEvent.Actor)));

        var vehicle = await (await App.Client().GetAsync($"/api/v1/vehicles/{Data.Age91}")).ReadJsonAsync();
        Assert.Equal(31_500m, vehicle.GetProperty("vehicle").GetProperty("listPrice").GetDecimal());
        Assert.Equal(JsonValueKind.Null, vehicle.GetProperty("vehicle").GetProperty("openAction").ValueKind);
    }

    private async Task CompleteAsync(int vehicleId, object body)
    {
        var (_, action) = await ProposeAsync(vehicleId, body);
        Assert.Equal(HttpStatusCode.OK, (await PatchAsync(action!.Id, new { status = "approved" }, "\"1\"", user: "minh")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PatchAsync(action.Id, new { status = "done" }, "\"2\"", user: "an")).StatusCode);
    }

    private async Task<int[]> StockIdsAsync(int dealershipId, string query = "")
    {
        var page = await (await App.Client().GetAsync($"/api/v1/dealerships/{dealershipId}/vehicles{query}")).ReadJsonAsync();
        return page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetInt32()).ToArray();
    }

    private async Task<JsonElement> SummaryAsync(int dealershipId) =>
        await (await App.Client().GetAsync($"/api/v1/dealerships/{dealershipId}/inventory-summary")).ReadJsonAsync();

    [Fact]
    public async Task Completing_a_wholesale_removes_the_vehicle_from_stock_and_from_the_aging_count()
    {
        var before = await SummaryAsync(Data.DealerId);

        await CompleteAsync(Data.Age200, new { type = "wholesale", note = "Thursday auction" });

        var after = await SummaryAsync(Data.DealerId);
        Assert.Equal(before.GetProperty("unitsInStock").GetInt32() - 1, after.GetProperty("unitsInStock").GetInt32());
        Assert.Equal(before.GetProperty("agingUnits").GetInt32() - 1, after.GetProperty("agingUnits").GetInt32());
        Assert.DoesNotContain(Data.Age200, await StockIdsAsync(Data.DealerId));
        Assert.Equal([Data.Age200], await StockIdsAsync(Data.DealerId, "?status=wholesaled"));

        var vehicle = await (await App.Client().GetAsync($"/api/v1/vehicles/{Data.Age200}")).ReadJsonAsync();
        Assert.Equal("wholesaled", vehicle.GetProperty("vehicle").GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, vehicle.GetProperty("recommendation").ValueKind);

        var (retry, _) = await ProposeAsync(Data.Age200, new { type = "promotion" });
        await AssertProblemAsync(retry, HttpStatusCode.UnprocessableEntity, "vehicle_not_in_stock");
    }

    [Fact]
    public async Task A_wholesaled_vehicle_is_not_counted_as_a_retail_sale_in_the_model_statistics()
    {
        await CompleteAsync(Data.Age200, new { type = "wholesale" });

        await using var scope = App.Services.CreateAsyncScope();
        var stats = await scope.ServiceProvider.GetRequiredService<IInventoryReadRepository>()
            .GetModelStatsAsync(TestApp.Today.AddDays(-90), default);

        var x3 = Assert.Single(stats, item => item.DealershipId == new DealershipId(Data.DealerId) && item.Model == "X3");
        Assert.Equal(1, x3.InStock);      // only the 120-day X3 is left
        Assert.Equal(0, x3.SoldInWindow); // the auction is not retail demand
    }

    [Fact]
    public async Task Completing_a_transfer_moves_the_vehicle_to_the_target_dealership_with_its_age()
    {
        await CompleteAsync(Data.Age120, new { type = "transfer", targetDealershipId = Data.OtherDealerId });

        Assert.DoesNotContain(Data.Age120, await StockIdsAsync(Data.DealerId));
        Assert.Contains(Data.Age120, await StockIdsAsync(Data.OtherDealerId));

        var vehicle = await (await App.Client().GetAsync($"/api/v1/vehicles/{Data.Age120}")).ReadJsonAsync();
        Assert.Equal(Data.OtherDealerId, vehicle.GetProperty("vehicle").GetProperty("dealershipId").GetInt32());
        Assert.Equal(120, vehicle.GetProperty("vehicle").GetProperty("ageDays").GetInt32());
    }

    [Fact]
    public async Task An_open_transfer_counts_as_inbound_stock_at_the_target_until_it_is_closed()
    {
        async Task<int> InboundX3Async()
        {
            await using var scope = App.Services.CreateAsyncScope();
            var stats = await scope.ServiceProvider.GetRequiredService<IInventoryReadRepository>()
                .GetModelStatsAsync(TestApp.Today.AddDays(-90), default);
            return stats.Single(item => item.DealershipId == new DealershipId(Data.OtherDealerId) && item.Model == "X3").InboundTransfers;
        }

        Assert.Equal(0, await InboundX3Async());

        var (_, action) = await ProposeAsync(Data.Age120, new { type = "transfer", targetDealershipId = Data.OtherDealerId });
        Assert.Equal(1, await InboundX3Async());

        await PatchAsync(action!.Id, new { status = "cancelled" }, "\"1\"");
        Assert.Equal(0, await InboundX3Async());
    }


    [Fact]
    public async Task Status_change_without_If_Match_is_428()
    {
        var (_, action) = await ProposeAsync(Data.Age91, new { type = "promotion" });
        await AssertProblemAsync(
            await PatchAsync(action!.Id, new { status = "approved" }, ifMatch: null),
            HttpStatusCode.PreconditionRequired,
            "precondition_required");
    }

    [Fact]
    public async Task Stale_etag_is_412_so_a_second_manager_cannot_overwrite_the_first()
    {
        var (_, action) = await ProposeAsync(Data.Age91, new { type = "promotion" });
        Assert.Equal(HttpStatusCode.OK, (await PatchAsync(action!.Id, new { status = "approved" }, "\"1\"", user: "minh")).StatusCode);

        var staleResponse = await PatchAsync(action.Id, new { status = "cancelled" }, "\"1\"", user: "an");

        var problem = await AssertProblemAsync(staleResponse, HttpStatusCode.PreconditionFailed, "version_mismatch");
        Assert.Equal(2, problem.GetProperty("currentVersion").GetInt32());
        var current = await (await App.Client().GetAsync($"/api/v1/actions/{action.Id}")).ReadAsync<ActionResponse>();
        Assert.Equal(ActionStatus.Approved, current.Status);
    }

    [Fact]
    public async Task Approving_your_own_proposal_is_422_and_leaves_it_proposed()
    {
        var (_, action) = await ProposeAsync(Data.Age91, new { type = "promotion" }, user: "lan");

        await AssertProblemAsync(
            await PatchAsync(action!.Id, new { status = "approved" }, "\"1\"", user: "lan"),
            HttpStatusCode.UnprocessableEntity,
            "self_approval_not_allowed");

        var current = await (await App.Client().GetAsync($"/api/v1/actions/{action.Id}")).ReadAsync<ActionResponse>();
        Assert.Equal(ActionStatus.Proposed, current.Status);
        Assert.Equal(1, current.Version);
        Assert.Equal(HttpStatusCode.OK, (await PatchAsync(action.Id, new { status = "approved" }, "\"1\"", user: "minh")).StatusCode);
    }

    [Fact]
    public async Task Skipping_approval_is_409()
    {
        var (_, action) = await ProposeAsync(Data.Age91, new { type = "promotion" });
        await AssertProblemAsync(
            await PatchAsync(action!.Id, new { status = "done" }, "\"1\""),
            HttpStatusCode.Conflict,
            "invalid_transition");
    }

    [Fact]
    public async Task Concurrent_writers_with_the_same_etag_exactly_one_wins()
    {
        var (_, action) = await ProposeAsync(Data.Age91, new { type = "promotion" });

        var responses = await Task.WhenAll(
            PatchAsync(action!.Id, new { status = "approved" }, "\"1\"", user: "minh"),
            PatchAsync(action.Id, new { status = "cancelled" }, "\"1\"", user: "an"));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.PreconditionFailed);
        var events = await (await App.Client().GetAsync($"/api/v1/actions/{action.Id}/events")).ReadAsync<List<ActionEventResponse>>();
        Assert.Equal(2, events.Count); // proposed + the single winning change
    }

    [Fact]
    public async Task Database_rejects_a_second_open_action_even_if_the_application_check_is_bypassed()
    {
        var vehicleId = new VehicleId(Data.Age200);

        await using var scope1 = App.Services.CreateAsyncScope();
        var repo1 = scope1.ServiceProvider.GetRequiredService<IActionRepository>();
        var uow1 = scope1.ServiceProvider.GetRequiredService<IUnitOfWork>();
        repo1.Add(VehicleAction.Create(vehicleId, ActionType.Other, null, null, null, "lan", TestApp.Now));
        Assert.Equal(SaveChangesResult.Saved, await uow1.SaveChangesAsync(default));

        await using var scope2 = App.Services.CreateAsyncScope();
        var repo2 = scope2.ServiceProvider.GetRequiredService<IActionRepository>();
        var uow2 = scope2.ServiceProvider.GetRequiredService<IUnitOfWork>();
        repo2.Add(VehicleAction.Create(vehicleId, ActionType.Other, null, null, null, "lan", TestApp.Now));
        Assert.Equal(SaveChangesResult.OpenActionConflict, await uow2.SaveChangesAsync(default));

        var openCount = await App.InDbAsync(db => db.VehicleActions.CountAsync(action => action.VehicleId == vehicleId));
        Assert.Equal(1, openCount);
    }

    [Fact]
    public async Task Repository_compare_and_swap_refuses_a_stale_version()
    {
        var (_, created) = await ProposeAsync(Data.Age91, new { type = "promotion" });
        var actionId = new ActionId(created!.Id);

        await using var scope1 = App.Services.CreateAsyncScope();
        await using var scope2 = App.Services.CreateAsyncScope();

        var copy1 = (await scope1.ServiceProvider.GetRequiredService<IActionRepository>().GetByIdAsync(actionId, default))!;
        var copy2 = (await scope2.ServiceProvider.GetRequiredService<IActionRepository>().GetByIdAsync(actionId, default))!;

        Assert.True(copy1.Transition(ActionStatus.Approved, "minh", null, TestApp.Now).IsSuccess);
        Assert.True(copy2.Transition(ActionStatus.Cancelled, "an", null, TestApp.Now).IsSuccess);

        Assert.Equal(SaveChangesResult.Saved, await scope1.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default));
        Assert.Equal(SaveChangesResult.ConcurrencyConflict, await scope2.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default));
    }

    [Fact]
    public async Task An_action_keeps_what_the_system_suggested_and_the_policy_version_behind_it()
    {
        var vehicle = await (await App.Client().GetAsync($"/api/v1/vehicles/{Data.Age91}")).ReadJsonAsync();
        var suggestion = vehicle.GetProperty("recommendation");
        var suggestedType = suggestion.GetProperty("type").GetString();
        var policyVersion = suggestion.GetProperty("policyVersion").GetString();
        Assert.Equal("price_reduction", suggestedType);
        Assert.Equal(InventoryPolicy.Default.Version, policyVersion);

        var (_, against) = await ProposeAsync(Data.Age91, new { type = "wholesale" });
        Assert.Equal(ActionType.PriceReduction, against!.SuggestedType);
        Assert.Equal(policyVersion, against.PolicyVersion);
        Assert.False(against.FollowedSuggestion);

        var (_, with) = await ProposeAsync(Data.Age120, new { type = "transfer", targetDealershipId = Data.OtherDealerId });
        Assert.Equal(ActionType.Transfer, with!.SuggestedType);
        Assert.True(with.FollowedSuggestion);

        var stored = await App.InDbAsync(db => db.VehicleActions.AsNoTracking().SingleAsync(a => a.Id == new ActionId(against.Id)));
        Assert.Equal(ActionType.PriceReduction, stored.SuggestedType);
        Assert.NotNull(stored.SuggestedTargetPrice);
        Assert.Equal(policyVersion, stored.PolicyVersion);
    }
}
