using System.Text.Json;
using PhialeGrid.Contracts.Security;
using Microsoft.Data.Sqlite;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

public sealed class DemoRepository : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record SalaryAccess(int? SalaryRead);
    private sealed record EmployeeDto(string Id, string Name, string Team, string Role, decimal? Salary, SalaryAccess? Access);
    private sealed record WarehouseAccess(int? CanUpdate);
    private sealed record WarehouseDto(string Id, string Name, string Note, WarehouseAccess? Access);

    private readonly SqliteConnection _db;

    public DemoRepository()
    {
        SQLitePCL.Batteries_V2.Init();
        // SQLite stays open for this window. Every launch starts with the same data.
        _db = new SqliteConnection("Data Source=:memory:");
        _db.Open();
        using var command = _db.CreateCommand();
        command.CommandText = """
            PRAGMA foreign_keys = ON;
            CREATE TABLE teams(id TEXT PRIMARY KEY, name TEXT NOT NULL);
            CREATE TABLE warehouses(id TEXT PRIMARY KEY, name TEXT NOT NULL, note TEXT NOT NULL);
            CREATE TABLE employees(
              id TEXT PRIMARY KEY, name TEXT NOT NULL, team_id TEXT NOT NULL REFERENCES teams(id),
              role TEXT NOT NULL, salary INTEGER NOT NULL,
              warehouse_id TEXT NOT NULL REFERENCES warehouses(id)
            );

            INSERT INTO teams VALUES ('ops','Operacje'), ('ship','Wysyłka');
            INSERT INTO warehouses VALUES
              ('BB','Bielsko-Biała','Odbiór od 6:00'),
              ('PO','Poznań','Wjazd od strony północnej'),
              ('GD','Gdańsk','Odbiór od 8:00');
            INSERT INTO employees VALUES
              ('anna','Anna Nowak','ops','leader',13200,'PO'),
              ('piotr','Piotr Lis','ops','worker',7800,'BB'),
              ('ewa','Ewa Wójcik','ship','leader',14100,'GD'),
              ('jan','Jan Kos','ship','worker',8200,'PO'),
              ('marta','Marta Zielińska','ops','director',18800,'PO');
            """;
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<Actor> ReadActors()
    {
        using var command = _db.CreateCommand();
        command.CommandText = """
            SELECT e.id, e.name || ' · ' || CASE e.role WHEN 'director' THEN 'dyrektor' WHEN 'leader' THEN 'lider' ELSE 'pracownik' END
                 || ' · ' || t.name || ' · ' || w.name
            FROM employees e JOIN teams t ON t.id=e.team_id
                 JOIN warehouses w ON w.id=e.warehouse_id
            ORDER BY CASE e.role WHEN 'leader' THEN 0 WHEN 'worker' THEN 1 ELSE 2 END, e.team_id, e.name
            """;
        using var reader = command.ExecuteReader();
        var actors = new List<Actor>();
        while (reader.Read()) actors.Add(new Actor(reader.GetString(0), reader.GetString(1)));
        return actors;
    }

    public IReadOnlyList<EmployeeRow> LoadEmployees(string actorId)
    {
        var jsonRows = ReadRows<EmployeeDto>(actorId, EmployeesSql);
        var employees = new List<EmployeeRow>(jsonRows.Length);

        foreach (var row in jsonRows)
        {
            bool canReadSalary = RequireDecision(row.Access?.SalaryRead);

            var salary = AbacValue<decimal?>.FromRestrictions(row.Salary, denyRead: !canReadSalary);

            employees.Add(new EmployeeRow(row.Id, row.Name, row.Team, row.Role, salary));
        }

        return employees;
    }

    public IReadOnlyList<WarehouseRow> LoadWarehouses(string actorId)
    {
        var jsonRows = ReadRows<WarehouseDto>(actorId, WarehousesSql);
        var warehouses = new List<WarehouseRow>(jsonRows.Length);

        foreach (var row in jsonRows)
        {
            bool canUpdateNote = RequireDecision(row.Access?.CanUpdate);
            var note = AbacValue<string>.FromRestrictions(row.Note, denyEdit: !canUpdateNote);
            warehouses.Add(new WarehouseRow(row.Id, row.Name) { Note = note });
        }

        return warehouses;
    }

    private T[] ReadRows<T>(string actorId, string sql)
    {
        using var command = _db.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$actor", actorId);
        var json = (string)command.ExecuteScalar()!;
        return JsonSerializer.Deserialize<T[]>(json, Json) ?? throw new JsonException("Brak tablicy rekordów z SQLite.");
    }

    private static bool RequireDecision(int? decision) => decision switch
    {
        0 => false,
        1 => true,
        _ => throw new JsonException("Brak prawidłowej decyzji ABAC w odpowiedzi SQLite.")
    };

    private const string EmployeesSql = """
        WITH visible AS (
          SELECT e.*, t.name AS team,
                 (actor.role = 'director' OR (actor.role = 'leader' AND actor.team_id = e.team_id)) AS can_read_salary
          FROM employees e JOIN teams t ON t.id=e.team_id
               JOIN employees actor ON actor.id=$actor
          ORDER BY t.id, e.role ASC, e.name
        )
        SELECT json_group_array(json_object(
          'id', id, 'name', name, 'team', team,
          'role', CASE role WHEN 'director' THEN 'Dyrektor' WHEN 'leader' THEN 'Lider' ELSE 'Pracownik' END,
          'salary', CASE WHEN can_read_salary=1 THEN salary ELSE NULL END,
          'access', json_object('salaryRead', can_read_salary)
        )) FROM visible
        """;

    private const string WarehousesSql = """
        SELECT json_group_array(json_object(
          'id', id, 'name', name, 'note', note,
          'access', json_object('canUpdate', can_update)
        ))
        FROM (
          SELECT w.*, (actor.warehouse_id=w.id) AS can_update
          FROM warehouses w JOIN employees actor ON actor.id=$actor
          ORDER BY w.name
        )
        """;

    public SqliteTransaction BeginTransaction() => _db.BeginTransaction();

    // Persistence also checks the current assignment. Display-time flags cannot authorize a write.
    public bool UpdateWarehouseNote(string actorId, string id, string note, SqliteTransaction transaction)
    {
        using var command = _db.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE warehouses SET note=$note WHERE id=$id
              AND EXISTS(SELECT 1 FROM employees WHERE id=$actor AND warehouse_id=$id)
            """;
        command.Parameters.AddWithValue("$actor", actorId);
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$note", note);
        return command.ExecuteNonQuery() == 1;
    }

    public void Dispose() => _db.Dispose();
}
