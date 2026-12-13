// Two made-up modules for ArchitectureTests: the module rule has to fail on Basket and pass on Checkout.

namespace ArchitectureSamples.Stock.Contracts
{
    public sealed class StockLevel(int count) { public int Count => count; }
}

namespace ArchitectureSamples.Stock
{
    public sealed class Shelf { public int Count { get; set; } }
}

namespace ArchitectureSamples.Shop
{
    /// <summary>Uses Stock's internals: a violation.</summary>
    public sealed class Basket { public int Left(Stock.Shelf shelf) => shelf.Count; }

    /// <summary>Uses only Stock's contract: allowed.</summary>
    public sealed class Checkout { public int Left(Stock.Contracts.StockLevel level) => level.Count; }
}
