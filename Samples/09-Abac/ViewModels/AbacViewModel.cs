using System.ComponentModel;
using PhialeGrid.Core.Columns;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

public sealed class AbacViewModel : INotifyPropertyChanged, IDisposable
{
    public static GridColumnDefinition[] EmployeeColumns { get; } =
    [
        new(nameof(EmployeeRow.Name), "Pracownik", width: 195, isEditable: false),
        new(nameof(EmployeeRow.Team), "Grupa", width: 150, isEditable: false),
        new(nameof(EmployeeRow.Role), "Funkcja", width: 140, isEditable: false),
        new(nameof(EmployeeRow.Salary), "Pensja (PLN)", width: 145, isEditable: false, valueType: typeof(decimal?))
    ];

    public static GridColumnDefinition[] WarehouseColumns { get; } =
    [
        new(nameof(WarehouseRow.Name), "Magazyn", width: 195, isEditable: false),
        new(nameof(WarehouseRow.Note), "Uwagi", width: 390, valueType: typeof(string))
    ];

    private readonly DemoRepository _repository = new();
    private AbacGridComposition? _composition;
    private string _status = string.Empty;

    public AbacViewModel()
    {
        try
        {
            Users = _repository.ReadActors();
        }
        catch
        {
            _repository.Dispose();
            throw;
        }
    }

    public IReadOnlyList<Actor> Users { get; }
    public Actor? ActiveUser { get; private set; }

    public string Status
    {
        get => _status;
        set
        {
            _status = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public AbacGridComposition OpenUser(Actor actor)
    {
        CloseUser();
        _composition = new AbacGridComposition(_repository, actor, EmployeeColumns, WarehouseColumns);
        ActiveUser = actor;
        Status = $"Aktywny użytkownik: {actor.Label}";
        return _composition;
    }

    public void CloseUser()
    {
        ActiveUser = null;
        _composition?.Dispose();
        _composition = null;
    }

    public void Dispose()
    {
        CloseUser();
        _repository.Dispose();
    }
}
