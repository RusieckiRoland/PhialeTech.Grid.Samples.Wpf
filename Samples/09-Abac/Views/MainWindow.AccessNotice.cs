using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using PhialeGrid.Contracts.Security;
using PhialeTech.PhialeGrid.Wpf.Surface.Presenters;
using GridControl = PhialeTech.PhialeGrid.Wpf.Controls.PhialeGrid;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

public partial class MainWindow
{
    private const string EditDeniedText = "Nie masz uprawnień do edycji tego pola w tym rekordzie.";
    private const string DeleteDeniedText = "Nie masz uprawnień do usunięcia tego rekordu.";

    private void WireWarehouseAccessNotice(GridControl grid)
    {
        // This demo supports editing notes. Cancel removal before it reaches the buffer.
        grid.DeleteConfirmation = (_, token) =>
        {
            token.ThrowIfCancellationRequested();
            ShowWarehouseNotice(DeleteDeniedText);
            return Task.FromResult(false);
        };

        grid.AddHandler(Mouse.PreviewMouseDownEvent, new MouseButtonEventHandler((_, args) =>
        {
            if (args.ChangedButton != MouseButton.Left || args.ClickCount != 2) return;
            var cell = Ancestor<GridCellPresenter>(args.OriginalSource as DependencyObject)?.CellData;
            if (cell?.ColumnKey == nameof(WarehouseRow.Note) && ReportWarehouseEditDenial(grid, cell.RowKey))
                args.Handled = true;
        }), handledEventsToo: true);

        grid.AddHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler((_, args) =>
        {
            if (args.Key is not (Key.F2 or Key.Enter) || grid.Runtime.Editing.IsSurfaceEditing) return;
            if (Ancestor<GridCellPresenter>(args.OriginalSource as DependencyObject) is null &&
                Ancestor<Button>(args.OriginalSource as DependencyObject) is not null) return;
            var cell = grid.Runtime.Surface.CurrentSnapshot.CurrentCell;
            if (cell?.ColumnKey == nameof(WarehouseRow.Note) && ReportWarehouseEditDenial(grid, cell.RowKey))
                args.Handled = true;
        }), handledEventsToo: true);

        grid.AddHandler(Button.ClickEvent, new RoutedEventHandler((_, args) =>
        {
            if (args.OriginalSource is not Button button || AutomationProperties.GetAutomationId(button) != "grid.edit")
                return;
            var cell = grid.Runtime.Surface.CurrentSnapshot.CurrentCell;
            if (cell is not null && ReportWarehouseEditDenial(grid, cell.RowKey)) args.Handled = true;
        }), handledEventsToo: true);
    }

    private bool ReportWarehouseEditDenial(GridControl grid, string rowKey)
    {
        var decision = grid.Runtime.Security.EvaluateData(rowKey, nameof(WarehouseRow.Note), GridDataAction.Update);
        var denied = decision.Reason is GridDenialReason.RecordAccess or GridDenialReason.FieldAccess;
        ShowWarehouseNotice(denied ? EditDeniedText : string.Empty);
        return denied;
    }

    private void ShowWarehouseNotice(string text)
    {
        WarehouseNotice.Text = text;
        if (text.Length > 0)
            UIElementAutomationPeer.FromElement(WarehouseNotice)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private static T? Ancestor<T>(DependencyObject? item) where T : DependencyObject
    {
        while (item is not null)
        {
            if (item is T result) return result;
            item = item is Visual or Visual3D ? VisualTreeHelper.GetParent(item) : LogicalTreeHelper.GetParent(item);
        }

        return null;
    }
}
