using System;
using System.Runtime.InteropServices;

namespace Awakening.Platform
{
    /// <summary>Calls into AwakeningLab.jslib. Outside a WebGL player these are never reached.</summary>
    internal static class Browser
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void AwakeningLabInit(string key);
        [DllImport("__Internal")] static extern string AwakeningLabStatus();
        [DllImport("__Internal")] static extern string AwakeningLabLoad();
        [DllImport("__Internal")] static extern void AwakeningLabSave(string raw, int generation);
        [DllImport("__Internal")] static extern double AwakeningLabNow();
        [DllImport("__Internal")] static extern string AwakeningLabTakeVisibility();
        [DllImport("__Internal")] static extern void AwakeningLabSend(string id, string url, string body);
        [DllImport("__Internal")] static extern string AwakeningLabPoll();
        [DllImport("__Internal")] static extern void AwakeningLabCancel();
        [DllImport("__Internal")] static extern void AwakeningLabDispose();
        [DllImport("__Internal")] static extern void AwakeningLabDownload(string text, string filename, string type);
        [DllImport("__Internal")] static extern int AwakeningLabTouchScreen();

        public static void Init(string key) => AwakeningLabInit(key);
        public static string Status() => AwakeningLabStatus();
        public static string Load() => AwakeningLabLoad();
        public static void Save(string raw, int generation) => AwakeningLabSave(raw, generation);
        public static double Now() => AwakeningLabNow();
        public static string TakeVisibility() => AwakeningLabTakeVisibility();
        public static void Send(string id, string url, string body) => AwakeningLabSend(id, url, body);
        public static string Poll() => AwakeningLabPoll();
        public static void Cancel() => AwakeningLabCancel();
        public static void Dispose() => AwakeningLabDispose();
        public static void Download(string text, string filename, string type) => AwakeningLabDownload(text, filename, type);
        public static bool TouchScreen() => AwakeningLabTouchScreen() != 0;
#else
        static Exception NotWeb() => new PlatformNotSupportedException("The browser bridge exists only in a WebGL player.");
        public static void Init(string key) => throw NotWeb();
        public static string Status() => throw NotWeb();
        public static string Load() => throw NotWeb();
        public static void Save(string raw, int generation) => throw NotWeb();
        public static double Now() => throw NotWeb();
        public static string TakeVisibility() => throw NotWeb();
        public static void Send(string id, string url, string body) => throw NotWeb();
        public static string Poll() => throw NotWeb();
        public static void Cancel() => throw NotWeb();
        public static void Dispose() => throw NotWeb();
        public static void Download(string text, string filename, string type) => throw NotWeb();
        public static bool TouchScreen() => throw NotWeb();
#endif
    }
}
