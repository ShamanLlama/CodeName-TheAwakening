using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Awakening.Core.Json;
using static Awakening.Core.Playtest.PlaytestJson;

namespace Awakening.Core.Playtest
{
    /// <summary>Persists the complete save envelope, including capture.Snapshot(gameState).
    /// Generations acknowledge completed durable writes, not scheduled writes.</summary>
    public interface IPlaytestStorage
    {
        bool Ready { get; }
        bool Writable { get; }
        bool Failed { get; }
        long SavedGeneration { get; }
        void Poll();
        long Persist();
    }

    /// <summary>Platform implementations enforce a 10 s timeout, 16 KiB response cap,
    /// no redirects, JSON content type, and omitted browser credentials.</summary>
    public interface IPlaytestTransport
    {
        void Send(string id, string endpoint, string body);
        IEnumerable<PlaytestResponse> PollResponses();
        void Cancel();
    }

    public sealed class PlaytestResponse
    {
        public string Id;
        public int Status;
        public string Body = "";
        public string RetryAfter = "";
    }

    /// <summary>Transport-independent port of playtest_client.gd. Call Process every frame;
    /// monotonicMilliseconds is the platform clock (performance.now on WebGL).</summary>
    public sealed class PlaytestOutbox
    {
        internal const string SavingReceipt = "Saving the server receipt…";
        readonly PlaytestCapture _capture;
        readonly IPlaytestStorage _storage;
        readonly IPlaytestTransport _transport;
        readonly Func<double> _monotonicMilliseconds;
        readonly Func<double> _unixSeconds;
        string _sending = "";
        string _prepared = "";
        long _generation = -1;
        long _expiryGeneration = -1;
        double _nextSend;
        double _flushAt;
        public string Notice { get; private set; } = "";

        public PlaytestOutbox(PlaytestCapture capture, IPlaytestStorage storage, IPlaytestTransport transport, Func<double> monotonicMilliseconds = null, Func<double> unixSeconds = null)
        {
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _monotonicMilliseconds = monotonicMilliseconds ?? (() => Stopwatch.GetTimestamp() * (1000d / Stopwatch.Frequency));
            _unixSeconds = unixSeconds ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d);
            _flushAt = _monotonicMilliseconds() + 20000;
        }
        public void Process()
        {
            _storage.Poll();
            // A later write may already have failed by the time we poll a durable receipt.
            if (_capture.ReceiptPending && _generation >= 0 && _storage.SavedGeneration >= _generation)
            {
                _capture.ReceiptSaved();
                Notice = "Receipt confirmed and saved locally.";
            }
            if (_storage.Failed)
            {
                _capture.UndoPendingReceipt();
                _capture.StopCapture("Storage is unavailable. Capture and sending stopped; export the local record.");
                Cancel();
                return;
            }
            if (!_storage.Ready || !_storage.Writable) return;
            // An expiry write can overlap a prepared request or a pending receipt.
            // Keep its generation separate and wait for durable removal before sending.
            if (_storage.SavedGeneration < _expiryGeneration) return;
            if (!_capture.Corrupt) _capture.Expire();
            if (_capture.ExpiryNeedsSave)
            {
                _expiryGeneration = _storage.Persist();
                if (_expiryGeneration < 0)
                {
                    _capture.StopCapture("Expired playtest records could not be removed from storage. Capture and sending stopped.");
                    return;
                }
                _capture.ExpiryNeedsSave = false;
                if (_storage.SavedGeneration < _expiryGeneration) return;
            }
            if (!_capture.Confirmed || _capture.ReceiptPending) return;
            if (_sending.Length != 0)
            {
                foreach (var response in _transport.PollResponses()) Completed(response.Id, response.Status, response.Body, response.RetryAfter);
                return;
            }
            if (_prepared.Length != 0)
            {
                if (_storage.SavedGeneration >= _generation)
                {
                    var job = _capture.FindJob(_prepared);
                    _prepared = "";
                    if (job.Count != 0) Send(job);
                }
                return;
            }
            double now = _monotonicMilliseconds();
            int staged = _capture.StagedCount;
            if (staged != 0 && (_capture.Urgent || staged >= PlaytestCapture.BatchEvents || now >= _flushAt))
            {
                if (_capture.SealBatch().Count != 0) _generation = _storage.Persist();
                _flushAt = now + 20000;
            }
            if (now < _nextSend) return;
            var next = _capture.NextJob();
            if (next.Count == 0) return;
            _capture.Attempted(next);
            _prepared = Str(next, "id");
            _generation = _storage.Persist();
            if (_generation < 0)
            {
                _prepared = "";
                _capture.StopCapture("Saving failed. No playtest request was sent.");
            }
        }
        void Send(Dictionary<string, object> job)
        {
            _sending = Str(job, "id");
            _nextSend = _monotonicMilliseconds() + 5000;
            Notice = "Sending pending records…";
            _transport.Send(_sending, Str(job, "endpoint"), Str(job, "body"));
        }
        void Completed(string id, int status, string body, string retryAfter)
        {
            if (id != _sending) return;
            _sending = "";
            var job = _capture.FindJob(id);
            if (job.Count == 0) return;
            if (status == 200 || status == 201)
            {
                if (!JsonReader.TryParse(body, out object receipt) || !(receipt is Dictionary<string, object> map) || _capture.ConfirmJob(job, map).Count == 0)
                {
                    _capture.Postpone(job);
                    Notice = "The server did not provide a valid receipt. Records remain pending.";
                }
                else Notice = SavingReceipt;
            }
            else if (status == 413 && _capture.SplitJob(job)) Notice = "Splitting the pending batch; event identifiers are unchanged.";
            else if (status == 0 || status == 429 || status >= 500)
            {
                _capture.Postpone(job, RetryAfterSeconds(retryAfter, _unixSeconds()));
                Notice = "Connection unavailable or collection paused. Records are saved for retry.";
            }
            else
            {
                _capture.Reject(job, "Collection rejected this run (HTTP " + status.ToString(CultureInfo.InvariantCulture) + "). Export the local record and contact the GTC operator.");
                Notice = _capture.Warning;
            }
            _generation = _storage.Persist();
            if (_generation < 0 && _capture.ReceiptPending)
            {
                _capture.UndoPendingReceipt();
                _capture.StopCapture("The receipt could not be saved. Records remain available for export.");
                Notice = _capture.Warning;
            }
        }
        public static double RetryAfterSeconds(string value, double? unixSeconds = null)
        {
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds) && !double.IsNaN(seconds) && !double.IsInfinity(seconds)) return Math.Max(0, seconds);
            // Same six-part HTTP date interpretation as Godot; its parser ignores weekday/zone.
            string[] parts = (value ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string[] months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
            if (parts.Length != 6 || Array.IndexOf(months, parts[2]) < 0) return 0;
            string date = parts[3] + "-" + (Array.IndexOf(months, parts[2]) + 1).ToString("00", CultureInfo.InvariantCulture) + "-" + parts[1].PadLeft(2, '0') + "T" + parts[4];
            if (!DateTimeOffset.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)) return 0;
            return Math.Max(0, parsed.ToUnixTimeSeconds() - (unixSeconds ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d));
        }
        public void Cancel()
        {
            _transport.Cancel();
            Notice = "";
            _sending = "";
            _prepared = "";
        }
        /// <summary>The controller uses this when the player stops participation.</summary>
        public void Withdraw()
        {
            _capture.Withdraw();
            Cancel();
            if (!_storage.Ready || !_storage.Writable || _storage.Failed || _storage.Persist() < 0)
                Notice = "Sharing stopped only in this window. Your choice was not saved.";
        }
    }
}
