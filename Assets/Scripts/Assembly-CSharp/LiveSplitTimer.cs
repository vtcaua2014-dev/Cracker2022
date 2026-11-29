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
        Fill(area, new Color(0.025f, 0.03f, 0.045f, 0.94f));
        Fill(new Rect(area.x, area.y, 3f * scale, h), accent);
        GUI.Label(new Rect(area.x + 9f * scale, area.y + 3f * scale, w - 18f * scale, 12f * scale),
            "LIVESPLIT  /  REAL TIME",
            TextStyle(Mathf.RoundToInt(9f * scale), TextAnchor.MiddleLeft, new Color(0.68f, 0.75f, 0.84f)));
        GUI.Label(new Rect(area.x + 7f * scale, area.y + 14f * scale, w - 13f * scale, 33f * scale),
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
