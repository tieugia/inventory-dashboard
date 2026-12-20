namespace Inventory.UnitTests.SharedKernel;

public class ResultTests
{
    [Fact]
    public void Success_result_exposes_value_and_matches_onSuccess()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
        Assert.Equal(42, result.Value);
        Assert.Equal("ok:42", result.Match(value => $"ok:{value}", error => error.Code));
    }

    [Fact]
    public void Failure_result_throws_when_accessing_value_and_matches_onFailure()
    {
        var error = Error.NotFound("item_not_found", "Missing");
        Result<int> result = error;

        Assert.True(result.IsFailure);
        Assert.False(result.IsSuccess);
        Assert.Equal(error, result.Error);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
        Assert.Equal("item_not_found", result.Match(_ => "ok", err => err.Code));
    }

    [Fact]
    public void Non_generic_result_matches_both_branches()
    {
        var ok = Result.Success();
        var fail = Result.Failure(Error.Conflict("dup", "Already exists"));

        Assert.Equal("yes", ok.Match(() => "yes", _ => "no"));
        Assert.Equal("dup", fail.Match(() => "yes", err => err.Code));
    }

    [Fact]
    public void TimeProvider_GetUtcNowMilliseconds_truncates_sub_millisecond_ticks()
    {
        var precise = new DateTimeOffset(2026, 6, 30, 3, 4, 5, 123, TimeSpan.Zero).AddTicks(4567);
        var clock = new FixedClock(precise);

        Assert.Equal(new DateTimeOffset(2026, 6, 30, 3, 4, 5, 123, TimeSpan.Zero), clock.GetUtcNowMilliseconds());
    }
}
