using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Awakening.Core.Json;

namespace Awakening.Platform
{
    /// <summary>Desktop save, atomic replacement and recovery copies.</summary>
    internal sealed class NativeSave : IDisposable
    {
        public string FilePath { get; }
        readonly NativeSaveLease _lease;

        public NativeSave(string directory)
        {
            FilePath = Path.Combine(directory, "save-v2.json");
            _lease = new NativeSaveLease(FilePath);
        }

        public bool TryAcquire() => _lease.TryAcquire();
        public void Dispose() => _lease.Dispose();

        static readonly Encoding StrictUtf8 = new UTF8Encoding(true, true);

        public string Read()
        {
            // File.Exists also returns false for inaccessible paths. Only a missing save is a fresh start.
            try
            {
                // Let a concurrent writer atomically replace this snapshot on Windows.
                using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                using var reader = new StreamReader(stream, StrictUtf8);
                return reader.ReadToEnd();
            }
            catch (FileNotFoundException) { return null; }
        }

        public void Write(string envelope)
        {
            _lease.EnsureOwned();
            // Never truncate another build's .tmp or follow a pre-existing link.
            string temporary = _lease.TemporaryPath;
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(envelope);
                writer.Flush();
                stream.Flush(true);
            }
            // A legacy writer can replace the marker without acquiring .writer.
            _lease.EnsureOwned();
            if (File.Exists(FilePath)) File.Replace(temporary, FilePath, null);
            else File.Move(temporary, FilePath);
        }

        public bool RetainRecovery() => RetainCopy(".recovery", null);

        public bool RetainRetired(string raw)
        {
            // DecodeSave has already retired the run in memory. Use the original envelope to keep that state.
            var envelope = (Dictionary<string, object>)JsonReader.Parse(raw);
            envelope.Remove("playtest");
            string json = JsonWriter.Write(envelope);
            return RetainCopy(".retired.json", StrictUtf8.GetBytes(json));
        }

        bool RetainCopy(string suffix, byte[] bytes)
        {
            try
            {
                _lease.EnsureOwned();
                bytes ??= File.ReadAllBytes(FilePath);
                string destination = FilePath + suffix;
                if (File.Exists(destination))
                {
                    if (bytes.SequenceEqual(File.ReadAllBytes(destination))) return true;
                    destination = FilePath + "." + Guid.NewGuid().ToString("N") + suffix;
                }
                using var stream = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
