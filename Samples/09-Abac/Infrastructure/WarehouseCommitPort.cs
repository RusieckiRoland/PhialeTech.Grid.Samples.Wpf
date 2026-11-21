using PhialeGrid.Core.Commit;

namespace PhialeTech.Grid.Samples.Wpf.AbacDemo;

public sealed class WarehouseCommitPort(DemoRepository repository, string actorId) : IGridCommitPort
{
    public Task<GridCommitResult> CommitAsync(ChangeSet changes, CancellationToken token)
    {
        using var transaction = repository.BeginTransaction();
        foreach (var change in changes.Changes)
        {
            token.ThrowIfCancellationRequested();
            if (change.Operation != ChangeOperation.Update || change.FieldChanges.Count != 1)
                return Task.FromResult(Result(changes, GridRecordCommitStatus.ValidationRejected, "Można zmienić tylko uwagi."));
            var field = change.FieldChanges.Single();
            if (field.FieldName != nameof(WarehouseRow.Note) || field.NewValue is not string note || note.Length > 160)
                return Task.FromResult(Result(changes, GridRecordCommitStatus.ValidationRejected, "Uwagi mogą mieć do 160 znaków."));
            if (!repository.UpdateWarehouseNote(actorId, change.TargetId, note, transaction))
                return Task.FromResult(Result(changes, GridRecordCommitStatus.ValidationRejected, "Nie masz uprawnień do edycji tego magazynu."));
        }
        token.ThrowIfCancellationRequested();
        transaction.Commit();
        return Task.FromResult(Result(changes, GridRecordCommitStatus.Succeeded));
    }

    private static GridCommitResult Result(ChangeSet changes, GridRecordCommitStatus status, string? message = null) =>
        new(changes.ChangeSetId, changes.Changes.Select(change =>
            new GridRecordCommitResult(change.TargetId, status, message: message, operation: change.Operation)).ToArray());
}
