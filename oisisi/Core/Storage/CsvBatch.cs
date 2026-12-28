using Core.Interfaces;
using Core.Serialization;

namespace Core.Storage;

// Priprema sve fajlove pre prve zamene. Ne garantuje oporavak posle pada procesa.
internal sealed class CsvBatch : IDisposable
{
    private sealed record Change(string Target, string Temp, string Backup, Action Apply);
    private readonly List<Change> _changes = new();

    public void Stage<T>(string path, List<T> rows, Action apply) where T : ISerializable, new()
    {
        string temp = $"{path}.{Guid.NewGuid():N}.tmp";
        _changes.Add(new(path, temp, temp + ".bak", apply));
        new Serializer<T>().ToCSV(temp, rows);
    }

    public void Commit()
    {
        var completed = new Stack<(Change Change, bool Existed)>();
        try
        {
            foreach (var change in _changes)
            {
                bool existed = File.Exists(change.Target);
                if (existed)
                    File.Replace(change.Temp, change.Target, change.Backup);
                else
                    File.Move(change.Temp, change.Target);
                completed.Push((change, existed));
            }
        }
        catch (Exception error)
        {
            foreach (var (change, existed) in completed)
            {
                try
                {
                    if (existed)
                        File.Move(change.Backup, change.Target, overwrite: true);
                    else
                        File.Delete(change.Target);
                }
                catch (Exception rollbackError)
                {
                    error.Data[change.Target] = rollbackError;
                }
            }
            throw;
        }

        foreach (var change in _changes)
            change.Apply();
        foreach (var change in _changes)
            Cleanup(change.Backup);
    }

    public void Dispose()
    {
        foreach (var change in _changes)
            Cleanup(change.Temp);
    }

    private static void Cleanup(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning("CSV cleanup: {0}", ex.Message);
        }
    }
}
