using PhialeGrid.Contracts;
using PhialeGrid.Contracts.Security;
using PhialeGrid.Core;
using PhialeGrid.Core.Capabilities;
using PhialeGrid.Core.Columns;
using PhialeGrid.Core.Data;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

public sealed class AbacGridComposition : IDisposable
{
    private readonly GridDataSession<EmployeeRow> _employeeData;
    private readonly GridDataSession<WarehouseRow> _warehouseData;

    public AbacGridComposition(DemoRepository repository, Actor actor,
        GridColumnDefinition[] employeeColumns, GridColumnDefinition[] warehouseColumns)
    {
        // The repository loads the values and their field permissions together.
        var employees = repository.LoadEmployees(actor.Id);
        var warehouses = repository.LoadWarehouses(actor.Id);

        try
        {
            _employeeData = GridDataBuilder.For<EmployeeRow>()
                .Columns(employeeColumns)
                .Key(row => row.Id)
                .Clone(row => row with { })
                .Records(employees)
                .Build();

            _warehouseData = GridDataBuilder.For<WarehouseRow>()
                .Columns(warehouseColumns)
                .Key(row => row.Id)
                .Clone(row => row with { })
                .Records(warehouses)
                .CommitUsing(new WarehouseCommitPort(repository, actor.Id))
                .Build();

            Employees = GridApiFactory.CreateDataBinding(_employeeData);
            Warehouses = GridApiFactory.CreateDataBinding(_warehouseData);
        }
        catch
        {
            _warehouseData?.Dispose();
            _employeeData?.Dispose();
            throw;
        }
    }

    public GridDataBinding Employees { get; }
    public GridDataBinding Warehouses { get; }

    public IGridApi CreateWarehouseRuntime()
    {
        var restrictions = GridRestrictions.CreateBuilder()
            .Deny(GridCapabilities.Analysis.Sort)
            .Deny(GridCapabilities.Analysis.Filter)
            .Deny(GridCapabilities.Analysis.Grouping)
            .Build();
        var runtime = GridApiFactory.CreateRuntime();
        try
        {
            runtime.Security.ConfigureRestrictions(restrictions);
            return runtime;
        }
        catch
        {
            runtime.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        _warehouseData.Dispose();
        _employeeData.Dispose();
    }
}
