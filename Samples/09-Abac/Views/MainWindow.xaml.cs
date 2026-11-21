using System.Windows;
using System.Windows.Controls;
using PhialeGrid.Contracts;
using PhialeGrid.Core;
using PhialeGrid.Core.Capabilities;
using PhialeGrid.Core.Columns;
using PhialeGrid.Core.Regions;
using PhialeGrid.Core.Summaries;
using GridControl = PhialeTech.PhialeGrid.Wpf.Controls.PhialeGrid;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

public partial class MainWindow : Window
{
    private readonly AbacViewModel _model;
    private bool _restoringSelection;

    public MainWindow()
    {
        InitializeComponent();
        _model = new AbacViewModel();
        DataContext = _model;
        Loaded += (_, _) => UserPicker.SelectedIndex = 0;
        Closed += (_, _) =>
        {
            CloseGrids();
            _model.Dispose();
        };
    }

    private void ChangeUser(object sender, SelectionChangedEventArgs args)
    {
        if (_restoringSelection || UserPicker.SelectedItem is not Actor actor || actor == _model.ActiveUser) return;

        // The view owns the active editor and asks before discarding its changes.
        var editing = (WarehouseHost.Content as GridControl)?.Runtime.Editing;
        if (editing?.IsCommitting == true)
        {
            RestoreSelection();
            _model.Status = "Poczekaj na zakończenie zapisu przed przełączeniem użytkownika.";
            return;
        }
        if (editing is not null && (editing.IsSurfaceEditing || editing.HasPendingEdits) &&
            MessageBox.Show(this, "Przełączenie użytkownika odrzuci niezapisane zmiany magazynu. Kontynuować?",
                "Zmiana użytkownika", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            RestoreSelection();
            return;
        }

        try
        {
            // Close the old controls before the ViewModel releases their data.
            CloseGrids();
            ShowGrids(_model.OpenUser(actor));
        }
        catch (Exception error)
        {
            CloseGrids();
            _model.CloseUser();
            RestoreSelection();
            _model.Status = "Nie można otworzyć widoku. " + error.Message;
        }
    }

    private void RestoreSelection()
    {
        _restoringSelection = true;
        try { UserPicker.SelectedItem = _model.ActiveUser; }
        finally { _restoringSelection = false; }
    }

    private void ShowGrids(AbacGridComposition grids)
    {
        var employees = CreateGrid(GridApiFactory.CreateRuntime(), grids.Employees, AbacViewModel.EmployeeColumns, readOnly: true);
        EmployeeHost.Content = employees;
        employees.Summaries = [new GridSummaryDescriptor(nameof(EmployeeRow.Salary), GridSummaryType.Sum)];
        employees.SetRegionVisibility(GridRegionKind.SummaryBottomRegion, true);

        var warehouses = CreateGrid(grids.CreateWarehouseRuntime(), grids.Warehouses, AbacViewModel.WarehouseColumns, readOnly: false);
        WarehouseHost.Content = warehouses;
        WireWarehouseAccessNotice(warehouses);
        warehouses.SetRegionVisibility(GridRegionKind.TopCommandRegion, true);
    }

    private static GridControl CreateGrid(IGridApi runtime,
        GridDataBinding data, GridColumnDefinition[] columns, bool readOnly)
    {
        GridControl? grid = null;
        try
        {
            grid = new GridControl
            {
                LanguageCode = "pl", IsPagingEnabled = false, IsGridReadOnly = readOnly,
                ShowStatusBar = false, ShowFilterRow = false,
                CapabilityPolicy = new DemoRegions(readOnly),
                Columns = columns, DataSession = data
            };
            grid.BindRuntime(runtime);
            return grid;
        }
        catch
        {
            if (grid?.IsRuntimeBound == true) grid.CloseRuntime();
            else runtime.Dispose();
            throw;
        }
    }

    private sealed class DemoRegions(bool employees) : IGridCapabilityPolicy
    {
        public bool CanViewRegion(GridRegionKind region) => region == GridRegionKind.CoreGridSurface ||
            region == (employees ? GridRegionKind.SummaryBottomRegion : GridRegionKind.TopCommandRegion);

        public bool CanExecuteCommand(string key) => true;
    }

    private void CloseGrids()
    {
        (EmployeeHost.Content as GridControl)?.CloseRuntime();
        (WarehouseHost.Content as GridControl)?.CloseRuntime();
        EmployeeHost.Content = null;
        WarehouseHost.Content = null;
        WarehouseNotice.Text = string.Empty;
    }
}
