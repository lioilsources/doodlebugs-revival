using System;
using System.Collections.Generic;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;

/// <summary>
/// UGS Analytics backend behind <see cref="Telemetry"/> (Prompts/37, decision
/// S12: anonymous, no prompt, opt-out in Settings, default ON).
///
/// - No account, no advertising id, no ATT prompt: UGS keys events to a
///   random installation id it generates itself.
/// - Nothing is sent before <c>UnityServices.InitializeAsync</c> finishes, so
///   early events (session_start, boot_mode, time_to_first_shot) wait in a
///   small queue and go out once collection starts.
/// - Without a linked UGS project (empty cloudProjectId) or offline, the init
///   fails or stalls; the game does not care and events stay log lines.
/// - The editor never sends: play-mode sessions would pollute the funnel.
/// - Switching stats OFF calls <c>RequestDataDeletion</c>, which stops
///   collection and asks UGS to erase what this install already sent.
/// </summary>
public static class UgsTelemetry
{
    private enum State { Off, Starting, Running, Failed }

    private const int QueueCap = 64;
    private static State _state = State.Off;
    private static readonly Queue<(string name, List<KeyValuePair<string, object>> fields)> _queue =
        new Queue<(string, List<KeyValuePair<string, object>>)>();

    public static bool IsRunning => _state == State.Running;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
#if UNITY_EDITOR
        Debug.Log("[Telemetry] Editor session - UGS Analytics is not started.");
#else
        Telemetry.Log("session_start", ("ui_language", Loc.Language));
        if (Telemetry.Enabled) Start();
        else _queue.Clear();
#endif
    }

    internal static void Record(string name, List<KeyValuePair<string, object>> fields)
    {
        switch (_state)
        {
            case State.Running:
                Send(name, fields);
                break;
            case State.Off:
            case State.Starting:
                if (_queue.Count >= QueueCap) _queue.Dequeue();
                _queue.Enqueue((name, fields));
                break;
            // Failed: log line only
        }
    }

    internal static void SetEnabled(bool on)
    {
#if !UNITY_EDITOR
        if (on)
        {
            if (_state == State.Running) AnalyticsService.Instance.StartDataCollection();
            else if (_state != State.Starting) Start();
            return;
        }
        if (_state == State.Running)
        {
            try
            {
                AnalyticsService.Instance.Flush();
                AnalyticsService.Instance.RequestDataDeletion();
            }
            catch (Exception e) { Debug.LogWarning($"[Telemetry] Opt-out failed: {e.Message}"); }
        }
        _queue.Clear();
#endif
    }

    private static async void Start()
    {
        _state = State.Starting;
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();
            if (!Telemetry.Enabled)   // switched off while we were waiting
            {
                _state = State.Off;
                _queue.Clear();
                return;
            }
            AnalyticsService.Instance.StartDataCollection();
            _state = State.Running;
            while (_queue.Count > 0)
            {
                var (name, fields) = _queue.Dequeue();
                Send(name, fields);
            }
        }
        catch (Exception e)
        {
            _state = State.Failed;
            _queue.Clear();
            Debug.LogWarning($"[Telemetry] UGS Analytics unavailable: {e.Message}");
        }
    }

    private static void Send(string name, List<KeyValuePair<string, object>> fields)
    {
        try
        {
            if (fields.Count == 0)
            {
                AnalyticsService.Instance.RecordEvent(name);
                return;
            }
            var e = new CustomEvent(name);
            foreach (var kv in fields) e.Add(kv.Key, kv.Value);
            AnalyticsService.Instance.RecordEvent(e);
        }
        catch (Exception ex) { Debug.LogWarning($"[Telemetry] {name} not sent: {ex.Message}"); }
    }
}
