using System;
using UnityEngine;

public sealed class LiveSplitTimer : DeviceStopwatchBase
{
    public float scale = 1f;
    protected override void Awake() { base.Awake(); position = new Vector2(20, 100); }
    private void OnGUI()
    {
        float w = 205f * scale, h = 62f * scale;
        Rect area = new Rect(position.x, position.y, w, h);
        Clamp(area); area.position = position;
        if (Event.current.type == EventType.Repaint)
        {
            Fill(area, new Color(0.045f, 0.055f, 0.09f, 0.88f));
            GUI.Label(new Rect(area.x + 8, area.y + 3, w - 16, 15 * scale),
                "LIVESPLIT  |  REAL TIME", TextStyle(Mathf.RoundToInt(10 * scale), TextAnchor.MiddleLeft, new Color(0.7f, 0.8f, 0.92f)));
            GUI.Label(new Rect(area.x + 8, area.y + 18 * scale, w - 16, 40 * scale),
                Clock(false), TextStyle(Mathf.RoundToInt(29 * scale), TextAnchor.MiddleRight,
                watch.IsRunning ? new Color(0.47f, 1f, 0.55f) : Color.white));
        }
        InputAndDrag(area);
    }
}
