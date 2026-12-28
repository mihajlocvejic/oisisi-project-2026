using System.Collections.Generic;
using System.IO;
using System.Text;
using Core.Interfaces;

namespace Core.Serialization
{
    public class Serializer<T> where T : ISerializable, new()
    {
        private const char Delimiter = '|';

        public void ToCSV(string fileName, List<T> objects)
        {
            string target = Path.GetFullPath(fileName);
            string directory = Path.GetDirectoryName(target)!;
            Directory.CreateDirectory(directory);

            // The temporary file must be on the same volume as the original.
            string temporary = Path.Combine(directory, $".{Path.GetFileName(target)}.{Guid.NewGuid():N}.tmp");
            bool created = false;
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true))
                    {
                        foreach (T obj in objects)
                            writer.WriteLine(string.Join(Delimiter.ToString(), obj.ToCSV()));
                    }
                    stream.Flush(flushToDisk: true);
                }

                // Replace only after all rows have been written and both streams are closed.
                if (File.Exists(target))
                    File.Replace(temporary, target, destinationBackupFileName: null);
                else
                    File.Move(temporary, target);
            }
            catch (Exception error)
            {
                if (created)
                {
                    try { File.Delete(temporary); }
                    catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
                    {
                        error.Data["TemporaryFileCleanupError"] = cleanupError;
                    }
                }
                throw;
            }
        }

        public List<T> FromCSV(string fileName, Action<T>? resolve = null)
        {
            List<T> objects = new List<T>();

            if (!File.Exists(fileName))
                return objects;

            int lineNumber = 0;
            foreach (string line in File.ReadLines(fileName))
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    T obj = new T();
                    obj.FromCSV(line.Split(Delimiter));
                    resolve?.Invoke(obj);
                    objects.Add(obj);
                }
                catch (Exception ex) when (ex is FormatException or ArgumentException
                    or OverflowException or InvalidOperationException or IndexOutOfRangeException)
                {
                    throw new FormatException(
                        $"Datoteka {Path.GetFileName(fileName)}, red {lineNumber}: {ex.Message}", ex);
                }
            }

            return objects;
        }
    }
}