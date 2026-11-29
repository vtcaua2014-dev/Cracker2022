using System;
using UnityEngine;

public sealed class LiveSplitTimer : DeviceStopwatchBase
{
    public float scale = 1f;

    private long displayedCentisecond = -1;
    private string displayedTime = "00:00.00";

    protected override void Awake() { base.Awake(); position = new Vector2(20, 100); }

    private void OnGUI()
    {
        float w = 174f * scale, h = 50f * scale;
        Rect area = new Rect(position.x, position.y, w, h);
        Clamp(area); area.position = position;
        InputAndDrag(area);

        if (Event.current.type != EventType.Repaint) return;

        Color accent = watch.IsRunning ? new Color(0.2f, 0.95f, 0.45f) : new Color(0.85f, 0.9f, 0.95f);
        // Keep the LiveSplit-inspired look compact: dark framed panel, status
        // accent and a single elapsed-time row (no splits or imported code).
        Fill(new Rect(area.x + 2f * scale, area.y + 3f * scale, w, h), new Color(0f, 0f, 0f, 0.45f));
        Fill(area, new Color(0.15f, 0.18f, 0.22f, 0.98f));
        Fill(new Rect(area.x + scale, area.y + scale, w - 2f * scale, h - 2f * scale), new Color(0.025f, 0.03f, 0.045f, 0.96f));
        Fill(new Rect(area.x + scale, area.y + scale, w - 2f * scale, scale), new Color(1f, 1f, 1f, 0.16f));
        Fill(new Rect(area.x + scale, area.y + h - 2f * scale, w - 2f * scale, scale), new Color(0f, 0f, 0f, 0.32f));
        Fill(new Rect(area.x + scale, area.y + scale, 3f * scale, h - 2f * scale), accent);
        GUI.Label(new Rect(area.x + 9f * scale, area.y + 2f * scale, w - 18f * scale, 13f * scale),
            "LIVESPLIT  /  REAL TIME",
            TextStyle(Mathf.RoundToInt(9f * scale), TextAnchor.MiddleLeft, new Color(0.68f, 0.75f, 0.84f)));
        Fill(new Rect(area.x + 8f * scale, area.y + 16f * scale, w - 16f * scale, scale), new Color(1f, 1f, 1f, 0.1f));
        GUI.Label(new Rect(area.x + 7f * scale, area.y + 15f * scale, w - 13f * scale, 32f * scale),
            GetDisplayTime(), TextStyle(Mathf.RoundToInt(25f * scale), TextAnchor.MiddleRight, accent));
    }

    private string GetDisplayTime()
    {
        long centisecond = watch.ElapsedMilliseconds / 10L;
        if (centisecond == displayedCentisecond) return displayedTime;

        displayedCentisecond = centisecond;
        TimeSpan elapsed = watch.Elapsed;
        string hours = elapsed.TotalHours >= 1 ? ((long)elapsed.TotalHours).ToString("00") + ":" : string.Empty;
        displayedTime = hours + elapsed.Minutes.ToString("00") + ":" + elapsed.Seconds.ToString("00") +
            "." + (elapsed.Milliseconds / 10).ToString("00");
        return displayedTime;
    }
}
