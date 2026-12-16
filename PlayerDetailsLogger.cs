using System;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VRC.SDKBase;
using VRC.SDK3.Persistence;
using VRC.Udon;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class PlayerDetailsLogger : UdonSharpBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI detailsText;
    public RectTransform detailsContentRect;
    public ScrollRect detailsScrollRect;

    public TextMeshProUGUI eventLogText;
    public RectTransform eventLogContentRect;
    public ScrollRect eventLogScrollRect;

    [Header("Settings")]
    public float refreshInterval = 1.0f;
    public int maxEventLines = 30;
    // Kept for inspector compatibility. Content height is now measured
    // from TMP preferredHeight, so these no longer drive sizing.
    public float lineHeight = 32f;
    public float logLineHeight = 24f;

    private const int MAX_PLAYERS = 82;
    private const string KEY_TZ_OFFSET = "PD_LocalUtcOffsetMin";
    private const int INVALID_OFFSET = -99999;

    private int[] _playerIds = new int[MAX_PLAYERS];
    private string[] _playerNames = new string[MAX_PLAYERS];
    private float[] _joinTimeSeconds = new float[MAX_PLAYERS];
    private int[] _utcOffsetMinutes = new int[MAX_PLAYERS];
    private bool[] _slotActive = new bool[MAX_PLAYERS];

    private string[] _eventLines;
    private int _eventCount = 0;
    private float _nextRefresh = 0f;

    private void Start()
    {
        _eventLines = new string[maxEventLines];

        VRCPlayerApi[] existing = new VRCPlayerApi[MAX_PLAYERS];
        VRCPlayerApi.GetPlayers(existing);
        for (int i = 0; i < existing.Length; i++)
        {
            VRCPlayerApi p = existing[i];
            if (p != null && p.IsValid())
            {
                RegisterPlayer(p, false);
                PullPlayerTimezoneOffset(p);
            }
        }

        TryPublishLocalTimezoneOffset();
        RebuildUI();
    }

    private void Update()
    {
        if (Time.time >= _nextRefresh)
        {
            _nextRefresh = Time.time + refreshInterval;
            TryPublishLocalTimezoneOffset();
            RebuildUI();
        }
    }

    public override void OnPlayerJoined(VRCPlayerApi player)
    {
        if (player == null || !player.IsValid()) return;

        RegisterPlayer(player, true);
        PullPlayerTimezoneOffset(player);

        if (player.isLocal)
        {
            TryPublishLocalTimezoneOffset();
        }

        RebuildUI();
    }

    public override void OnPlayerRestored(VRCPlayerApi player)
    {
        if (player == null || !player.IsValid()) return;

        if (player.isLocal)
        {
            TryPublishLocalTimezoneOffset();
        }

        PullPlayerTimezoneOffset(player);
        RebuildUI();
    }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        if (player == null) return;

        string pName = !string.IsNullOrEmpty(player.displayName)
            ? player.displayName
            : FindCachedName(player.playerId);

        RemovePlayer(player.playerId);

        string myLocalClock = FormatClockFromDateTime(DateTime.Now);
        PushEvent($"<color=#FF6B6B>- {myLocalClock} - {pName} left</color>");
        RebuildUI();
        ScrollLogToBottom();
    }

    public override void OnPlayerDataUpdated(VRCPlayerApi player, PlayerData.Info[] infos)
    {
        if (player == null || !player.IsValid()) return;

        PullPlayerTimezoneOffset(player);
        RebuildUI();
    }

    private int GetLocalUtcOffsetMinutes()
    {
        return Mathf.RoundToInt((float)(DateTime.Now - DateTime.UtcNow).TotalMinutes);
    }

    private void TryPublishLocalTimezoneOffset()
    {
        VRCPlayerApi local = Networking.LocalPlayer;
        if (local == null || !local.IsValid()) return;

        int offsetMinutes = GetLocalUtcOffsetMinutes();

        int localSlot = FindSlotById(local.playerId);
        if (localSlot != -1)
        {
            _utcOffsetMinutes[localSlot] = offsetMinutes;
        }

        PlayerData.SetInt(KEY_TZ_OFFSET, offsetMinutes);
    }

    private void PullPlayerTimezoneOffset(VRCPlayerApi player)
    {
        if (player == null || !player.IsValid()) return;

        int slot = FindSlotById(player.playerId);
        if (slot == -1) return;

        if (player.isLocal)
        {
            _utcOffsetMinutes[slot] = GetLocalUtcOffsetMinutes();
            return;
        }

        if (PlayerData.HasKey(player, KEY_TZ_OFFSET))
        {
            _utcOffsetMinutes[slot] = PlayerData.GetInt(player, KEY_TZ_OFFSET);
        }
    }

    private void RegisterPlayer(VRCPlayerApi player, bool logJoinEvent)
    {
        int id = player.playerId;
        int existingIdx = FindSlotById(id);
        if (existingIdx != -1)
        {
            _playerNames[existingIdx] = player.displayName;
            return;
        }

        int freeIdx = FindFreeSlot();
        if (freeIdx == -1) return;

        _slotActive[freeIdx] = true;
        _playerIds[freeIdx] = id;
        _playerNames[freeIdx] = player.displayName;
        _joinTimeSeconds[freeIdx] = Time.time;
        _utcOffsetMinutes[freeIdx] = player.isLocal ? GetLocalUtcOffsetMinutes() : INVALID_OFFSET;

        if (logJoinEvent)
        {
            string myLocalClock = FormatClockFromDateTime(DateTime.Now);
            PushEvent($"<color=#6BFF8E>+ {myLocalClock} - {player.displayName} joined</color>");
            ScrollLogToBottom();
        }
    }

    private void RemovePlayer(int playerId)
    {
        int idx = FindSlotById(playerId);
        if (idx == -1) return;

        _slotActive[idx] = false;
        _playerIds[idx] = -1;
        _playerNames[idx] = string.Empty;
        _joinTimeSeconds[idx] = 0f;
        _utcOffsetMinutes[idx] = INVALID_OFFSET;
    }

    private void RebuildUI()
    {
        if (detailsText != null)
        {
            string body = string.Empty;
            int shown = 0;

            for (int i = 0; i < MAX_PLAYERS; i++)
            {
                if (!_slotActive[i]) continue;

                VRCPlayerApi p = VRCPlayerApi.GetPlayerById(_playerIds[i]);
                if (p == null || !p.IsValid()) continue;

                if (_utcOffsetMinutes[i] == INVALID_OFFSET)
                {
                    PullPlayerTimezoneOffset(p);
                }

                float elapsed = Mathf.Max(0f, Time.time - _joinTimeSeconds[i]);
                string elapsedStr = FormatElapsed(elapsed);
                string playerLocalClock = FormatLocalClockForSlot(i);

                string tags = string.Empty;
                if (p.isMaster)
                {
                    tags += " [master]";
                }
                if (p.isLocal)
                {
                    tags += " (you)";
                }

                string line = $"{elapsedStr} ({playerLocalClock}) - {_playerNames[i]}{tags}";
                body = shown == 0 ? line : $"{body}\n{line}";
                shown++;
            }

            detailsText.text = shown > 0 ? body : "No players in instance";
            // Measure the real rendered height (accounts for word-wrap,
            // long names, rich-text tags). lines * lineHeight under-counted
            // wrapped lines, so content was clipped instead of scrolling.
            UpdateContentHeight(detailsContentRect, detailsText);
        }

        if (eventLogText != null)
        {
            if (_eventCount == 0)
            {
                eventLogText.text = "No join/leave events yet";
                UpdateContentHeight(eventLogContentRect, eventLogText);
            }
            else
            {
                string logBody = string.Empty;
                for (int i = 0; i < _eventCount; i++)
                {
                    logBody = i == 0 ? _eventLines[i] : $"{logBody}\n{_eventLines[i]}";
                }
                eventLogText.text = logBody;
                UpdateContentHeight(eventLogContentRect, eventLogText);
            }
        }
    }

    private void UpdateContentHeight(RectTransform contentRect, TextMeshProUGUI text)
    {
        if (contentRect == null || text == null) return;
        // Force TMP to re-layout so preferredHeight reflects the new text
        // and the current Content width (wrapping). Without this, the
        // height lags one frame / one rebuild behind.
        Canvas.ForceUpdateCanvases();
        // + padding: 4 top + 4 bottom from the Text rect, plus a little slack
        // so the last line's descenders are never cut off.
        float desiredHeight = text.preferredHeight + 12f;
        Vector2 size = contentRect.sizeDelta;
        size.y = Mathf.Max(40f, desiredHeight);
        contentRect.sizeDelta = size;
        // Re-layout once more now the Content height changed, then keep
        // the log pinned to the bottom if it was already there.
        Canvas.ForceUpdateCanvases();
    }

    private void ScrollLogToBottom()
    {
        if (eventLogScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            eventLogScrollRect.verticalNormalizedPosition = 0f;
        }
    }

    private string FormatLocalClockForSlot(int slot)
    {
        if (slot < 0 || slot >= MAX_PLAYERS || !_slotActive[slot])
        {
            return FormatClockFromDateTime(DateTime.Now);
        }

        int offset = _utcOffsetMinutes[slot];
        if (offset == INVALID_OFFSET)
        {
            return "--:-- --";
        }

        DateTime userLocalTime = DateTime.UtcNow.AddMinutes(offset);
        return FormatClockFromDateTime(userLocalTime);
    }

    private string FormatClockFromDateTime(DateTime dt)
    {
        int hour24 = dt.Hour;
        int minute = dt.Minute;
        string period = hour24 >= 12 ? "PM" : "AM";
        int hour12 = hour24 % 12;
        if (hour12 == 0) hour12 = 12;
        return $"{hour12:00}:{minute:00} {period}";
    }

    private string FormatElapsed(float totalSeconds)
    {
        int totalSec = Mathf.FloorToInt(totalSeconds);
        int minutes = totalSec / 60;
        int seconds = totalSec % 60;
        return $"{minutes:00}:{seconds:00}";
    }

    private void PushEvent(string entry)
    {
        if (_eventLines == null || maxEventLines <= 0) return;

        if (_eventCount < maxEventLines)
        {
            _eventLines[_eventCount] = entry;
            _eventCount++;
        }
        else
        {
            for (int i = 1; i < maxEventLines; i++)
            {
                _eventLines[i - 1] = _eventLines[i];
            }
            _eventLines[maxEventLines - 1] = entry;
        }
    }

    private int FindSlotById(int id)
    {
        for (int i = 0; i < MAX_PLAYERS; i++)
        {
            if (_slotActive[i] && _playerIds[i] == id) return i;
        }
        return -1;
    }

    private string FindCachedName(int id)
    {
        int idx = FindSlotById(id);
        return idx != -1 ? _playerNames[idx] : $"Player#{id}";
    }

    private int FindFreeSlot()
    {
        for (int i = 0; i < MAX_PLAYERS; i++)
        {
            if (!_slotActive[i]) return i;
        }
        return -1;
    }
}