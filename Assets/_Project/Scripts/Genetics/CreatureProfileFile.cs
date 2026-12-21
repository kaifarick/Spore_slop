using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace SporeSlop.Genetics
{
    // One writer for a local profile. Keep the latest confirmation in both copies so a
    // damaged main file normally recovers the current body, even just after a death.
    public sealed class CreatureProfileFile : IDisposable
    {
        readonly string _path;
        FileStream _lease;
        static readonly UTF8Encoding Utf8 = new(false, true);

        public CreatureProfileFile(string directory)
        {
            Directory.CreateDirectory(directory);
            _path = Path.Combine(directory, "lineage.json");
            var lease = new FileStream(_path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            try
            {
                lease.Lock(0, 1);
                _lease = lease;
            }
            catch
            {
                lease.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            _lease?.Dispose();
            _lease = null;
        }

        public bool Recovered { get; private set; }

        public T Load<T>(Func<string, T> decode) where T : class
        {
            if (_lease == null) throw new ObjectDisposedException(nameof(CreatureProfileFile));
            string backup = _path + ".bak";
            Recovered = false;
            if (File.Exists(_path))
            {
                try
                {
                    return decode(File.ReadAllText(_path, Utf8));
                }
                catch (Exception e) when ((e is InvalidDataException || e is ArgumentException) && File.Exists(backup))
                {
                    Debug.LogWarning("Повреждён профиль Плюха. Проверяю резервную копию.");
                }
            }
            if (!File.Exists(backup)) return null;
            var recovered = decode(File.ReadAllText(backup, Utf8));
            Recovered = true;
            return recovered;
        }

        public void Save(string json)
        {
            if (_lease == null) throw new ObjectDisposedException(nameof(CreatureProfileFile));
            var bytes = Utf8.GetBytes(json);
            Replace(_path, bytes);
            Replace(_path + ".bak", bytes);
        }

        static void Replace(string path, byte[] bytes)
        {
            string pending = path + ".tmp";
            using (var stream = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path))
                File.Replace(pending, path, null);
            else
                File.Move(pending, path);
        }
    }
}
