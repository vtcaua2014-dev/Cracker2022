using System;
using UnityEngine;

public sealed class Chrono : DeviceStopwatchBase
{
    public Color digitColor = Color.white;
    public Color backgroundColor = Color.black;
    public float scale = 1f;
    public bool showMilliseconds = true;
    protected override void Awake() { base.Awake(); position = new Vector2(20, 100); }
    private void OnGUI()
    {
        float w = 38f * scale, h = 30f * scale, gap = 3f * scale;
        Rect area = new Rect(position.x, position.y, w * 3f + gap * 2f, h + (showMilliseconds ? 18f * scale : 0));
        Clamp(area); area.position = position;
        TimeSpan t = watch.Elapsed;

        if (Event.current.type == EventType.Repaint)
        {
            GUIStyle style = TextStyle(Mathf.RoundToInt(23f * scale), TextAnchor.MiddleCenter, digitColor);
            for (int i = 0; i < 3; i++)
            {
                Rect tile = new Rect(position.x + i * (w + gap), position.y, w, h);
                Fill(tile, backgroundColor); GUI.Label(tile, (i == 0 ? (long)t.TotalHours : i == 1 ? t.Minutes : t.Seconds).ToString("00"), style);
            }
            if (showMilliseconds)
                GUI.Label(new Rect(position.x, position.y + h, area.width, 18f * scale),
                    t.Milliseconds.ToString("000"), TextStyle(Mathf.RoundToInt(13f * scale), TextAnchor.MiddleRight, digitColor));
        }
        InputAndDrag(area);
    }
}
