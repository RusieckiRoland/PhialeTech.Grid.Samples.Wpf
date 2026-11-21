using PhialeGrid.Contracts.Security;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

public sealed record EmployeeRow(string Id, string Name, string Team, string Role, AbacValue<decimal?> Salary);
