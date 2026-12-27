using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Awakening.Core.Json;

namespace Awakening.Platform
{
    /// <summary>The OS lock survives marker changes. Only the marker is visible to legacy builds.</summary>
    internal sealed class NativeSaveLease : IDisposable
    {
        readonly string _path;
        string LockPath => _path + ".lock";
        string Owner => Path.Combine(LockPath, "owner.json");
        readonly string _token = Guid.NewGuid().ToString("N");
        static readonly Encoding StrictUtf8 = new UTF8Encoding(true, true);
        FileStream _lease;

        public NativeSaveLease(string path) => _path = path;
        public string TemporaryPath => TemporaryFor(_token);
        string TemporaryFor(string token) => _path + "." + token + ".tmp";

#if !UNITY_WEBGL || UNITY_EDITOR
        // Unity's Linux Mono enforces FileShare.None within one process only.
        [DllImport("libc", EntryPoint = "flock")]
        static extern int Flock(int fd, int operation);
        const int Exclusive = 2, NonBlocking = 4;
#endif

        public bool TryAcquire()
        {
            FileStream lease = null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                // Never unlink this file. All writers must lock the same inode, including during crash recovery.
                string writerPath = _path + ".writer";
                lease = new FileStream(writerPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                if ((File.GetAttributes(writerPath) & FileAttributes.ReparsePoint) != 0) return false;
#if !UNITY_WEBGL || UNITY_EDITOR
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) &&
                    Flock(lease.SafeFileHandle.DangerousGetHandle().ToInt32(), Exclusive | NonBlocking) != 0) return false;
#endif
                string writerId = WriterId(lease);
                if (Directory.Exists(LockPath))
                {
                    var previous = ReadOwner(Owner);
                    if (!CanRecover(previous, writerId)) return false;
                    RemoveMarker(previous);
                }
                // Publish the owner and its directory together. Never expose an empty lock after a crash.
                string staging = LockPath + "." + _token;
                Directory.CreateDirectory(staging);
                try
                {
                    using var process = Process.GetCurrentProcess();
                    File.WriteAllText(Path.Combine(staging, "owner.json"), JsonWriter.Write(new Dictionary<string, object>
                    {
                        ["pid"] = process.Id, ["token"] = _token, ["writer"] = writerId,
                    }));
                    Directory.Move(staging, LockPath);
                }
                finally
                {
                    if (Directory.Exists(staging)) Directory.Delete(staging, true);
                }
                _lease = lease;
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
            finally
            {
                if (_lease == null) lease?.Dispose();
            }
        }

        static Dictionary<string, object> ReadOwner(string path)
        {
            try
            {
                return JsonReader.TryParse(File.ReadAllText(path, StrictUtf8), out var value)
                    ? value as Dictionary<string, object> : null;
            }
            catch (DecoderFallbackException) { return null; }
        }

        // Identify the locked file, not just its name. If .writer was removed while
        // open on Linux, a new lock on its replacement says nothing about the owner.
        static string WriterId(FileStream lease)
        {
            if (lease.Length == 0)
            {
                var id = Guid.NewGuid();
                var data = id.ToByteArray();
                lease.Write(data, 0, data.Length);
                lease.Flush(true);
                return id.ToString("N");
            }
            var bytes = new byte[16];
            if (lease.Length == bytes.Length && lease.Read(bytes, 0, bytes.Length) == bytes.Length)
                return new Guid(bytes).ToString("N");
            // Preserve unknown contents and require the PID check on the next open.
            return Guid.NewGuid().ToString("N");
        }

        static bool CanRecover(Dictionary<string, object> owner, string writerId)
        {
            if (owner == null || !owner.TryGetValue("token", out var token) || !(token is string text)
                || string.IsNullOrEmpty(text) || !owner.TryGetValue("pid", out var pid) || !(pid is double id)
                || id <= 0 || id > int.MaxValue || id != Math.Floor(id)) return false;

            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
                && !RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return false;

            // A matching OS lock proves the lease ended even if the PID was recycled.
            if (owner.TryGetValue("writer", out var writer))
            {
                if (!Guid.TryParseExact(writer as string, "N", out _) || !Guid.TryParseExact(text, "N", out _)) return false;
                if (Equals(writer, writerId)) return true;
            }

            // A legacy owner may still be running without .writer. Never evict on an
            // ambiguous lookup (including insufficient permission to inspect a process).
            try
            {
                using var process = Process.GetProcessById((int)id);
                return false;
            }
            catch (ArgumentException) { return true; }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception
                || ex is NotSupportedException) { return false; }
        }

        void RemoveMarker(Dictionary<string, object> owner)
        {
            if (owner.ContainsKey("writer"))
            {
                // Only a validated GUID or our own token reaches this path.
                string temporary = TemporaryFor((string)owner["token"]);
                if (File.Exists(temporary)) File.Delete(temporary);
            }
            string staging = LockPath + "." + _token;
            Directory.Move(LockPath, staging);
            string detached = Path.Combine(staging, "owner.json");
            try
            {
                // Older builds can replace the marker between the PID check and the move.
                var moved = ReadOwner(detached);
                if (moved == null || !moved.TryGetValue("token", out var token) || !Equals(token, owner["token"]))
                    throw new IOException("Save ownership changed during release.");
            }
            catch
            {
                Directory.Move(staging, LockPath);
                throw;
            }
            File.Delete(detached);
            Directory.Delete(staging);
        }

        bool IsMine(Dictionary<string, object> owner) =>
            owner != null && owner.TryGetValue("token", out var token) && Equals(token, _token);

        public void EnsureOwned()
        {
            if (_lease == null || !IsMine(ReadOwner(Owner))) throw new IOException("The save is not locked for writing.");
        }

        public void Dispose()
        {
            if (_lease == null) return;
            try
            {
                var owner = ReadOwner(Owner);
                if (IsMine(owner)) RemoveMarker(owner);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
            finally
            {
                _lease.Dispose();
                _lease = null;
            }
        }
    }
}
