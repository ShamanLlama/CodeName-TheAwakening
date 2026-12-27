using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Awakening.Core.Json;
using Awakening.Core.Save;
using UnityEngine;

namespace Awakening.Platform
{
    /// <summary>A browser focus or visibility change, stamped with the monotonic clock.</summary>
    public readonly struct VisibilityChange
    {
        public readonly long At;
        public readonly bool Focused;
        public readonly bool Visible;

        public VisibilityChange(long at, bool focused, bool visible)
        {
            At = at;
            Focused = focused;
            Visible = visible;
        }
    }

    /// <summary>
    /// One writer per save.
    /// WebGL: the whole save envelope goes into one IndexedDB transaction (shared with the Godot
    /// build: database lucid-awakening-save-v1, key = save path) and a Web Lock keeps a second
    /// window from writing or sending. Native: a temporary file, flush and atomic rename, and a
    /// session-long exclusive lease next to the save. A generation number tells the outbox when a save that
    /// holds a batch is durable, so nothing is sent before it is saved.
    /// </summary>
    public sealed class GameStorage
    {
        /// <summary>The Godot build's save path, which is also the IndexedDB key on the web.</summary>
        public const string SaveKey = "user://save-v2.json";

        public bool Ready { get; private set; }
        public bool Writable { get; private set; }
        public bool Failed { get; private set; }
        public int SavedGeneration { get; private set; }
        public int Generation { get; private set; }
        /// <summary>Native save file; empty on the web.</summary>
        public string FilePath => _native?.FilePath ?? "";

        static readonly Stopwatch Clock = Stopwatch.StartNew();
        NativeSave _native;
        bool _web;

#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool IsWeb => true;
#else
        public static bool IsWeb => false;
#endif

        public void Initialize(string nativeDirectory = null)
        {
            _web = IsWeb;
            if (_web)
            {
                Browser.Init(SaveKey);
                return;
            }
            _native = new NativeSave(nativeDirectory ?? Application.persistentDataPath);
            Writable = _native.TryAcquire();
            Ready = true;
        }

        public void Poll()
        {
            if (!_web) return;
            if (!(JsonReader.Parse(Browser.Status()) is Dictionary<string, object> status)) return;
            Ready = status["ready"] is bool ready && ready;
            Writable = status["writable"] is bool writable && writable;
            Failed = status["failed"] is bool failed && failed;
            SavedGeneration = status["saved"] is double saved ? (int)saved : SavedGeneration;
        }

        /// <summary>The stored save text, or null when missing. Read and decoding errors propagate.</summary>
        public string LoadRaw()
        {
            if (_web) return Browser.Load();
            return _native?.Read();
        }

        // Settings can commit from the title, before a run starts. Protect the original
        // bytes before handing the session a replacement envelope.
        public (SaveEnvelope save, bool blocked, string notice) LoadSave(Func<SaveEnvelope> newSave)
        {
            string raw;
            try { raw = LoadRaw(); }
            catch (DecoderFallbackException) { return RecoverUnreadable(newSave); }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return BlockLoad(newSave(), "Storage is unavailable. You can play, but this session will not save.");
            }
            if (raw == null) return (newSave(), false, "");
            SaveEnvelope decoded = SaveData.DecodeSave(raw);
            if (decoded == null) return RecoverUnreadable(newSave);
            string notice = SaveData.TakeRetiredNotice(decoded);
            if (notice != "" && !_web && Writable && !_native.RetainRetired(raw))
                return BlockLoad(decoded, "The previous run could not be backed up. This session continues in memory.");
            return (decoded, false, notice);
        }

        (SaveEnvelope save, bool blocked, string notice) RecoverUnreadable(Func<SaveEnvelope> newSave)
        {
            if (_web || !Writable)
                return (newSave(), true, "This save is unreadable. It has been retained. This session continues in memory.");
            return _native.RetainRecovery()
                ? (newSave(), false, "This save could not be read. A recovery copy has been saved.")
                : BlockLoad(newSave(), "The old save could not be backed up. This session continues in memory.");
        }

        (SaveEnvelope save, bool blocked, string notice) BlockLoad(SaveEnvelope save, string notice)
        {
            // The lease is still ours, but even a direct Persist must leave the original untouched.
            if (_native != null && Writable) Failed = true;
            return (save, true, notice);
        }

        /// <summary>Writes the save. Returns its generation, or -1 when storage cannot write.</summary>
        public int Persist(string envelope)
        {
            if (!Ready || !Writable || Failed || string.IsNullOrEmpty(envelope)) return -1;
            Generation++;
            if (_web)
            {
                Browser.Save(envelope, Generation);
                return Generation;
            }
            try
            {
                _native.Write(envelope);
                SavedGeneration = Generation;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Failed = true;
                Writable = false;
                return -1;
            }
            return Generation;
        }

        /// <summary>Monotonic milliseconds: performance.now() on the web, a stopwatch natively.</summary>
        public long Now() => _web ? (long)Browser.Now() : Clock.ElapsedMilliseconds;

        public List<VisibilityChange> VisibilityChanges()
        {
            var changes = new List<VisibilityChange>();
            if (!_web) return changes;
            if (!(JsonReader.Parse(Browser.TakeVisibility()) is List<object> entries)) return changes;
            foreach (object entry in entries)
                if (entry is Dictionary<string, object> e)
                    changes.Add(new VisibilityChange((long)(double)e["at"], (bool)e["focused"], (bool)e["visible"]));
            return changes;
        }

        public void Dispose()
        {
            if (_web) Browser.Dispose();
            else _native?.Dispose();
            Writable = false;
        }

        /// <summary>Returns the requested browser download or native path, or null on write failure.</summary>
        public string Download(string text, string filename)
        {
            if (_web)
            {
                Browser.Download(text, filename, "application/json");
                return filename;
            }
            if (string.IsNullOrEmpty(FilePath)) return null;
            try
            {
                string directory = Path.Combine(Path.GetDirectoryName(FilePath), "reports");
                Directory.CreateDirectory(directory);
                foreach (char invalid in Path.GetInvalidFileNameChars()) filename = filename.Replace(invalid, '_');
                string path = Path.Combine(directory, filename);
                File.WriteAllText(path, text);
                Application.OpenURL(new Uri(directory).AbsoluteUri);
                return path;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return null;
            }
        }

        // WebGL's framebuffer can have several device pixels per CSS pixel.
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal", EntryPoint = "AwakeningViewportShortSide")]
        public static extern int ViewportShortSide();
#else
        public static int ViewportShortSide() => Mathf.Min(Screen.width, Screen.height);
#endif

        public static bool TouchScreen()
        {
            if (IsWeb) return Browser.TouchScreen();
            // Desktop players (Linux, Steam) get the mouse layout: Unity reports touch support on
            // desktops that merely have a touch-capable input stack, which Godot did not.
            return Application.isMobilePlatform && Input.touchSupported;
        }
    }
}
