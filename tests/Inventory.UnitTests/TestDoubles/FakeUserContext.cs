using Inventory.Application.Abstractions.Authentication;

namespace Inventory.UnitTests.TestDoubles;

internal sealed class FakeUserContext(string actor = "lan") : IUserContext
{
    public string Actor { get; set; } = actor;
}
