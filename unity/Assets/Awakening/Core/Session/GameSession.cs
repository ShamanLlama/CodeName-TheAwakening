using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Playtest;
using Awakening.Core.Rules;
using Awakening.Core.Save;

namespace Awakening.Core.Session
{
    /// <summary>A chronicle entry or a refused command. Presentation chooses its sound and toast.</summary>
    public sealed class GameEvent
    {
        public int Id, Month;
        public string Message;
        public bool Refused;
    }

    /// <summary>
    /// Owns commands, save envelope and consent. SessionClock accounts time and PlaytestObservations records changes.
    /// Construct after platform loading with the decoded save, config, monotonic millisecond clock
    /// and persist(envelope) callback (scheduled generation, or -1 on failure). Capture may be injected
    /// for deterministic UUID/wall time; the constructor configures it and restores consent only
    /// when writable (blocked=false). The callback must serialize the envelope during the call.
    ///
    /// Unity integration: GameController forwards its commands/settings, ShowStart/ShowGame and
    /// dialog Hold/Release here. Update polls storage/outbox, then calls Process(unscaledDeltaTime,
    /// storage.Failed). OnApplicationFocus forwards to OnApplicationFocus(focused, IsWeb); the web
    /// drains timestamped GameStorage.VisibilityChanges through visibilityChanges, mapping each
    /// observation to SessionVisibilityChange. Use Storage.Now for the injected clock, and
    /// envelope => Storage.Persist(SaveData.EncodeSave(envelope)) for persistence. Outbox's storage
    /// adapter calls Commit; cancelPendingRequests cancels its transport on withdrawal. Recovery
    /// copies, audio, rendering, download and disposing storage/outbox remain in the controller.
    /// Subscribe Changed to redraw and Events to chronicle/toasts/audio. Screen is presentation
    /// state only: swapping Unity elements must call ShowStart/ShowGame, not mutate game rules.
    /// Public State/settings mirror the controller; callers replacing State must call LabTouch
    /// before and LabSync afterwards. Normal gameplay uses the command methods instead.
    /// </summary>
    public sealed class GameSession
    {
        public event Action Changed;
        public event Action<List<GameEvent>> Events;
        public GameState State;
        public SaveSettings Settings;
        public bool TutorialComplete;
        public Dictionary<string, object> LastResult;
        public Annals Annals => _save.Annals;
        public bool Blocked;
        public string StorageNotice = "";
        public PlaytestCapture Lab { get; }
        public SessionScreen Screen => _clock.Screen;
        public int Holds => _clock.Holds;
        public bool Focused => _clock.Focused;
        public bool Visible => _clock.Visible;

        readonly SessionClock _clock;
        readonly PlaytestObservations _observations;
        readonly Func<long> _now;
        readonly Func<SaveEnvelope, long> _persist;
        readonly Func<IEnumerable<SessionVisibilityChange>> _visibilityChanges;
        readonly Action _cancelPendingRequests;
        readonly Func<string> _newSeed;
        readonly SaveEnvelope _save;
        long _labSavedAt, _labCheckpointAt;
        long? _withdrawalGeneration;

        public GameSession(SaveEnvelope save, Dictionary<string, object> options,
            Func<long> monotonicMilliseconds, Func<SaveEnvelope, long> persist,
            PlaytestCapture lab = null, bool blocked = false,
            Func<IEnumerable<SessionVisibilityChange>> visibilityChanges = null,
            Action cancelPendingRequests = null, Func<string> newSeed = null)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _now = monotonicMilliseconds ?? throw new ArgumentNullException(nameof(monotonicMilliseconds));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
            _visibilityChanges = visibilityChanges;
            _cancelPendingRequests = cancelPendingRequests;
            _newSeed = newSeed ?? (() => Guid.NewGuid().ToString("N").Substring(0, 8));
            State = save.State;
            Settings = SaveData.WithDefaultSettings(save.Settings);
            TutorialComplete = save.TutorialComplete;
            LastResult = save.LastResult;
            // A run that ended before this record existed still counts.
            Annals.Record(State);
            Blocked = blocked;
            Lab = lab ?? new PlaytestCapture();
            _observations = new PlaytestObservations(Lab);
            Lab.Configure(options ?? new Dictionary<string, object>(), save.Playtest ?? new Dictionary<string, object>());
            if (!Blocked) Lab.Restore();
            _labSavedAt = _labCheckpointAt = _now();
            _clock = new SessionClock(_labSavedAt);
        }

        /// <summary>Run once per frame after polling storage/outbox. Frame simulation caps at 0.5 s.</summary>
        public void Process(double delta, bool storageFailed = false)
        {
            if (storageFailed && !Blocked)
            {
                Blocked = true;
                StorageNotice = "Saving is unavailable. This session continues in memory.";
                Lab.StopCapture("Storage is unavailable. Capture and sending stopped; export the local record.");
                Changed?.Invoke();
            }
            LabTouch();
            if (Lab.Capturing())
            {
                long now = _now();
                if (now - _labCheckpointAt >= 20000) LabCheckpoint("periodic");
                if (now - _labSavedAt >= 5000) Commit();
            }
            int months = _clock.TakeMonths(State, delta);
            if (months > 0) Advance(months);
        }

        public void OnApplicationFocus(bool focused, bool web = false)
        {
            if (!web)
            {
                LabTouch();
                _clock.Observe(focused, Visible);
                LabSync();
                LabCheckpoint("focus_changed");
            }
            if (!focused && State != null && GameEngine.IsActive(State) && State.Speed != 0) SetSpeed(0);
        }

        public void ShowStart()
        {
            LabTouch();
            _clock.Show(SessionScreen.Start);
            LabSync();
        }

        public void ShowGame()
        {
            LabTouch();
            if (!Blocked && State?.God == OldGods.Cthulhu && !Lab.SessionLive)
            {
                Lab.Resume(Capture(State));
                ResetCaptureTime();
            }
            _clock.Show(SessionScreen.Game);
            LabSync();
            Commit();
        }

        public void Hold()
        {
            LabTouch();
            _clock.Hold();
            LabSync();
            LabCheckpoint("menu_changed");
        }

        public void Release()
        {
            LabTouch();
            _clock.Release();
            LabSync();
            LabCheckpoint("menu_changed");
        }

        public void Begin(string difficulty, string seed, OldGod god = null)
        {
            god ??= OldGods.Cthulhu;
            if (OldGods.Find(god.Id) != god) throw new ArgumentException("Unregistered Old God.", nameof(god));
            LabTouch();
            if (State != null && Lab.Capturing())
                Lab.EmitEvent("run_abandoned", new Dictionary<string, object> { ["reason"] = "replaced_by_new_run" }, Capture(State), "ended");
            // Godot strip_edges removes controls/ASCII spaces, but preserves Unicode seed characters.
            string chosen = PlaytestJson.StripEdges(seed ?? "");
            if (chosen.Length == 0) chosen = _newSeed();
            State = GameEngine.CreateGameState(difficulty, chosen, god);
            if (!Blocked && god == OldGods.Cthulhu) Lab.StartRun(Capture(State));
            ResetCaptureTime();
            LabSync();
            ShowGame();
        }

        public void Abandon()
        {
            LabTouch();
            if (State != null) Lab.EmitEvent("run_abandoned", new Dictionary<string, object> { ["reason"] = "explicit_abandon" }, Capture(State), "ended");
            State = null;
            Commit();
            ShowStart();
        }

        public void Place(string regionId)
        {
            LabTouch();
            Apply(GameEngine.PlaceStartingFoothold(State, regionId), "starting_region_selected", new Dictionary<string, object> { ["region"] = regionId });
        }

        public void Act(string actionId, string regionId)
        {
            LabTouch();
            Apply(GameEngine.PerformAction(State, actionId, regionId), "action_performed", new Dictionary<string, object> { ["action"] = actionId, ["region"] = regionId });
        }

        /// <summary>Take a talent of the in-run tree (alignment-5); replaces the doctrine.</summary>
        public void TakeTalent(string id)
        {
            LabTouch();
            if (State == null) return;
            var talent = id != null && State.God.Tree.Talents.TryGetValue(id, out TalentDefinition found) ? found : null;
            int slot = State.Talents.Count + 1;
            Apply(GameEngine.TakeTalent(State, id), "talent_taken", new Dictionary<string, object>
            {
                ["talent"] = id, ["branch"] = talent?.Branch, ["tier"] = talent?.Tier ?? 0, ["slot"] = slot,
            });
        }

        /// <summary>
        /// Invoke a capstone that acts once (alignment-6: The world forgets), including its playtest observation.
        /// </summary>
        public void InvokeCapstone(string talentId)
        {
            LabTouch();
            if (State == null) return;
            Apply(GameEngine.InvokeCapstone(State, talentId), "capstone_invoked", new Dictionary<string, object> { ["talent"] = talentId });
        }

        public void Awaken()
        {
            LabTouch();
            Apply(CthulhuRite.StartAwakening(State), "awakening_started", new Dictionary<string, object>());
        }

        /// <summary>End the run when its objective allows concession.</summary>
        public void Concede()
        {
            LabTouch();
            if (State == null || !GameEngine.CanConcede(State)) return;
            GameState before = State;
            State = GameEngine.Concede(State);
            _observations.Transition(before, State);
            FinishCommand();
        }

        public void SetSpeed(int speed)
        {
            if (State == null || !GameEngine.IsActive(State)) return;
            LabTouch();
            GameState next = GameEngine.SetGameSpeed(State, speed);
            // Godot compares dictionaries by value: choosing the current speed is a no-op.
            if (ReferenceEquals(next, State) || next.Speed == State.Speed) return;
            GameState before = State;
            State = next;
            _observations.SpeedChanged(before, State);
            _clock.ResetFraction();
            LabSync();
            if (Lab.Capturing()) LabCheckpoint("menu_changed");
            else Commit();
        }

        /// <summary>Playtest control: advances time without granting anything.</summary>
        public void DebugAdvance(int months)
        {
            LabTouch();
            if (State != null) Lab.EmitEvent("capture_gap", Gap(), Capture(State));
            Advance(months);
        }

        static Dictionary<string, object> Gap() => new Dictionary<string, object> { ["reason"] = "unknown_time", ["missing_events"] = null };

        public void Advance(int months)
        {
            LabTouch();
            GameState before = State;
            // Observe each month: a long advance can both spawn and expire a threat.
            // Preserve the engine's stop at alignment even though it is still active.
            for (int month = 0; month < Math.Min(months, Balance.Deadline); month++)
            {
                GameState previous = State;
                State = GameEngine.AdvanceSimulation(State, 1);
                if (ReferenceEquals(State, previous)) break;
                _observations.Transition(previous, State);
                if (GameEngine.IsOver(State) || previous.Status == "playing" && State.Status == "alignment") break;
                if (State.God.CurrentPage(State)?.Id is "relic" or "revelation" or "translation") break;
            }
            if (ReferenceEquals(State, before)) return;
            LabSync();
            var fresh = State.Log.Where(e => e.Id >= before.NextLogId).Select(e => new GameEvent { Id = e.Id, Month = e.Month, Message = e.Message }).ToList();
            if (before.Status != State.Status && GameEngine.IsOver(State))
            {
                LastResult = SaveData.ResultFor(State);
                Annals.Record(State);
            }
            Commit();
            Events?.Invoke(fresh);
        }

        void Apply(CommandResult result, string kind, Dictionary<string, object> payload)
        {
            if (!result.Ok)
            {
                Events?.Invoke(new List<GameEvent> { new GameEvent { Id = -1, Month = State.ElapsedMonths, Message = result.Message, Refused = true } });
                return;
            }
            GameState before = State;
            State = result.State;
            _observations.Command(before, State, kind, payload);
            FinishCommand();
        }

        void FinishCommand()
        {
            if (GameEngine.IsOver(State))
            {
                LastResult = SaveData.ResultFor(State);
                Annals.Record(State);
            }
            LabSync();
            Commit();
            LogEntry last = State.Log[State.Log.Count - 1];
            Events?.Invoke(new List<GameEvent> { new GameEvent { Id = last.Id, Month = last.Month, Message = last.Message } });
        }

        public void SetAudio(bool muted, double volume)
        {
            Settings.Muted = muted;
            Settings.Volume = volume;
            Commit();
        }

        public void SetUiScale(double scale) { Settings.UiScale = scale; Commit(); }
        public void SetReducedMotion(bool reduced) { Settings.ReducedMotion = reduced; Commit(); }
        public bool HintSeen(string id) => Settings.Hints.Contains(id);
        public void MarkHint(string id)
        {
            if (HintSeen(id)) return;
            Settings.Hints.Add(id);
            Commit();
        }

        public void CompleteTutorial()
        {
            LabTouch();
            if (State != null && !TutorialComplete) Lab.Checkpoint("tutorial_completed", null, Capture(State));
            TutorialComplete = true;
            Commit();
        }

        /// <summary>Persist the entire envelope; a failed write stops capture and further writes.</summary>
        public long Commit()
        {
            long generation = -1;
            if (!Blocked)
            {
                generation = _persist(Envelope());
                _labSavedAt = _now();
                if (generation < 0)
                {
                    Blocked = true;
                    StorageNotice = "Saving is unavailable. This session continues in memory.";
                    Lab.StopCapture("Saving is unavailable. Capture stopped; export the local record.");
                }
            }
            Changed?.Invoke();
            return generation;
        }

        /// <summary>Preserve unknown save fields. Serialize immediately; this is the owned envelope.</summary>
        public SaveEnvelope Envelope()
        {
            _save.Version = 2;
            _save.State = State;
            _save.Settings = Settings;
            _save.TutorialComplete = TutorialComplete;
            _save.LastResult = LastResult;
            _save.Playtest = Lab.Snapshot(State == null ? null : Capture(State));
            return _save;
        }

        /// <summary>Null for a refused comment, -1 for memory only, otherwise the generation awaiting storage.</summary>
        public long? SubmitPlaytestComment(string text)
        {
            if (!Lab.QueueComment(text)) return null;
            return Commit();
        }

        public static CaptureState Capture(GameState s) => PlaytestObservations.Capture(s);

        public void SetParticipation(bool accepted)
        {
            LabTouch();
            if (accepted)
            {
                if (Blocked || !Lab.Accept()) return;
                _withdrawalGeneration = null;
                if (State?.God == OldGods.Cthulhu && Screen == SessionScreen.Game) Lab.Resume(Capture(State));
            }
            else
            {
                _cancelPendingRequests?.Invoke();
                Lab.Withdraw();
            }
            ResetCaptureTime();
            LabSync();
            long generation = Commit();
            if (!accepted) _withdrawalGeneration = generation;
        }

        /// <summary>The start screen asks once per round before the first run on this device.</summary>
        public bool NeedsParticipationChoice() => Lab.Configured() && !Blocked && !Lab.Corrupt && !Lab.Confirmed && !Lab.Answered();

        public void DeclineParticipation()
        {
            Lab.Decline();
            Commit();
        }

        public string PlaytestStatus(string outboxNotice = "", long savedGeneration = 0)
        {
            if (_withdrawalGeneration is long generation)
            {
                if (generation >= 0 && savedGeneration >= generation)
                    return "Sharing stopped. Unsent records were cleared from the active save.";
                if (Blocked || generation < 0)
                    return "Sharing stopped only in this window. Your choice was not saved. Stop sharing in a writable window or previous records may still be sent.";
                return "Sharing stopped here. Keep this window open while your choice is saved.";
            }
            if (!string.IsNullOrEmpty(Lab.Warning)) return Lab.Warning;
            if (!Lab.Configured()) return "Playtest collection is not configured in this build.";
            if (State != null && State.God != OldGods.Cthulhu) return "This playtest round only records Cthulhu runs.";
            if (Blocked) return StorageNotice;
            if (!Lab.Confirmed) return "Not sharing. Participation is optional; any pending records stay on this device until you join.";
            if (Lab.PendingEvents() > 0) return $"{Lab.PendingEvents()} records pending. {outboxNotice}";
            if (Lab.ReceiptPending) return PlaytestOutbox.SavingReceipt;
            return Lab.Data.TryGetValue("receipt", out object receipt) && receipt is Dictionary<string, object> confirmed && confirmed.Count > 0
                ? "Receipt confirmed and saved locally." : "Participation enabled. No receipt yet.";
        }

        public static Dictionary<string, object> Spent(GameState before, GameState after) => PlaytestObservations.Spent(before, after);

        public string LabCurrentMode() => _clock.Mode(State);

        public void LabSync() => _clock.Sync(State);

        // A fresh run, resumed capture or consent change starts a new checkpoint interval.
        void ResetCaptureTime()
        {
            _labCheckpointAt = _now();
            _clock.Account(_labCheckpointAt);
        }

        void LabAccount(long at)
        {
            var (milliseconds, mode, gap) = _clock.Account(at);
            if (milliseconds == 0 || !Lab.Capturing()) return;
            Lab.Tick(milliseconds, mode);
            if (gap) Lab.EmitEvent("capture_gap", Gap(), Capture(State));
        }

        /// <summary>Account observed time before changing a command, screen, hold or focus.</summary>
        public void LabTouch()
        {
            if (_visibilityChanges != null)
                foreach (SessionVisibilityChange entry in _visibilityChanges())
                {
                    LabAccount(entry.At);
                    bool visibilityChanged = Visible != entry.Visible;
                    _clock.Observe(entry.Focused, entry.Visible);
                    LabSync();
                    if (State != null)
                        Lab.EmitEvent("time_checkpoint", new Dictionary<string, object> { ["reason"] = visibilityChanged ? "visibility_changed" : "focus_changed" }, Capture(State));
                }
            LabAccount(_now());
            LabSync();
        }

        void LabCheckpoint(string reason)
        {
            if (State == null || !Lab.Capturing()) return;
            Lab.EmitEvent("time_checkpoint", new Dictionary<string, object> { ["reason"] = reason }, Capture(State));
            _labCheckpointAt = _now();
            Commit();
        }
    }
}
