using PhialeGrid.Contracts.Security;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

public sealed record WarehouseRow(string Id, string Name)
{
    // The native editor updates a working copy. Save writes it to SQLite.
    public AbacValue<string> Note { get; set; }
}
