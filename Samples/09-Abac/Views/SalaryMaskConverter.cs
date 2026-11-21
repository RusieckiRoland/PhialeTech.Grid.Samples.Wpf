using System.Globalization;
using System.Windows.Data;
using PhialeGrid.Contracts.Security;
using PhialeGrid.Core.Surface;
using GridControl = PhialeTech.PhialeGrid.Wpf.Controls.PhialeGrid;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

// A rendering choice for this demo. The Grid still owns the read decision.
public sealed class SalaryMaskConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values.Length == 2 &&
        values[0] is GridCellSurfaceItem { ColumnKey: nameof(EmployeeRow.Salary) } cell &&
        values[1] is GridControl { IsRuntimeBound: true } grid &&
        !grid.Runtime.Security.EvaluateData(cell.RowKey, cell.ColumnKey, GridDataAction.Read).IsAllowed;

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
