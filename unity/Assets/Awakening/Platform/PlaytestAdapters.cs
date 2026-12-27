using System;
using System.Collections.Generic;
using System.Text;
using Awakening.Core.Playtest;
using Awakening.Core.Json;
using UnityEngine.Networking;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Awakening.Platform.EditorTests")]

namespace Awakening.Platform
{
    /// <summary>
    /// The outbox persists by saving the whole game envelope, which holds its batches, through the
    /// controller; storage reports which generation is durable.
    /// </summary>
    public sealed class PlaytestStorageAdapter : IPlaytestStorage
    {
        readonly GameStorage _storage;
        readonly Func<long> _commit;

        public PlaytestStorageAdapter(GameStorage storage, Func<long> commit)
        {
            _storage = storage;
            _commit = commit;
        }

        public bool Ready => _storage.Ready;
        public bool Writable => _storage.Writable;
        public bool Failed => _storage.Failed;
        public long SavedGeneration => _storage.SavedGeneration;
        public void Poll() => _storage.Poll();
        public long Persist() => _commit();
    }

    // Stop reading as soon as the decoded response exceeds the same byte cap as WebGL.
    internal sealed class PlaytestDownload : DownloadHandlerScript
    {
        readonly byte[] _body = new byte[16384];
        int _count;
        public bool Oversized { get; private set; }
        public string Body => Oversized ? "" : Encoding.UTF8.GetString(_body, 0, _count);

        protected override bool ReceiveData(byte[] data, int length) => Append(data, length);

        internal bool Append(byte[] data, int length)
        {
            if (Oversized || length > _body.Length - _count)
            {
                Oversized = true;
                return false;
            }
            if (length > 0) Buffer.BlockCopy(data, 0, _body, _count, length);
            _count += length;
            return true;
        }
    }

    /// <summary>Playtest POSTs through the browser bridge (WebGL) or UnityWebRequest (native).</summary>
    public sealed class PlaytestTransportAdapter : IPlaytestTransport
    {
        readonly List<PlaytestResponse> _startFailures = new List<PlaytestResponse>();
        readonly Dictionary<string, UnityWebRequest> _requests = new Dictionary<string, UnityWebRequest>();

        public void Send(string id, string endpoint, string body)
        {
            if (GameStorage.IsWeb)
            {
                Browser.Send(id, endpoint, body);
                return;
            }
            UnityWebRequest request = null;
            try
            {
                request = new UnityWebRequest(endpoint, UnityWebRequest.kHttpVerbPOST);
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)) { contentType = "application/json" };
                request.downloadHandler = new PlaytestDownload();
                request.timeout = 10;
                request.redirectLimit = 0;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SendWebRequest();
                _requests[id] = request;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is UriFormatException)
            {
                request?.Dispose();
                // Clear the outbox's in-flight marker via the normal network failure path.
                _startFailures.Add(new PlaytestResponse { Id = id });
            }
        }

        public IEnumerable<PlaytestResponse> PollResponses()
        {
            var responses = new List<PlaytestResponse>();
            if (GameStorage.IsWeb)
            {
                if (JsonReader.Parse(Browser.Poll()) is List<object> entries)
                    foreach (object entry in entries)
                        if (entry is Dictionary<string, object> e)
                            responses.Add(new PlaytestResponse { Id = (string)e["id"], Status = (int)(double)e["status"], Body = e["body"] as string ?? "", RetryAfter = e["retry_after"] as string ?? "" });
                return responses;
            }
            responses.AddRange(_startFailures);
            _startFailures.Clear();
            var done = new List<string>();
            foreach (KeyValuePair<string, UnityWebRequest> pair in _requests)
            {
                UnityWebRequest request = pair.Value;
                if (!request.isDone) continue;
                done.Add(pair.Key);
                bool answered = request.result == UnityWebRequest.Result.Success || request.result == UnityWebRequest.Result.ProtocolError;
                var download = (PlaytestDownload)request.downloadHandler;
                if (!answered || download.Oversized)
                    responses.Add(new PlaytestResponse { Id = pair.Key });
                else
                    responses.Add(new PlaytestResponse
                    {
                        Id = pair.Key, Status = (int)request.responseCode,
                        Body = download.Body,
                        RetryAfter = request.GetResponseHeader("Retry-After") ?? "",
                    });
                request.Dispose();
            }
            foreach (string id in done) _requests.Remove(id);
            return responses;
        }

        public void Cancel()
        {
            if (GameStorage.IsWeb)
            {
                Browser.Cancel();
                return;
            }
            foreach (UnityWebRequest request in _requests.Values)
            {
                request.Abort();
                request.Dispose();
            }
            _requests.Clear();
            _startFailures.Clear();
        }
    }
}
