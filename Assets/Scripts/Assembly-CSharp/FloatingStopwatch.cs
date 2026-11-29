using System;
using UnityEngine;

public sealed class FloatingStopwatch : DeviceStopwatchBase
{
    public float fontSize = 25f;
    public Color background = new Color(0.18f, 0.62f, 0.53f, 0.78f);
    protected override void Awake() { base.Awake(); position = new Vector2(20, 80); }
    private void OnGUI()
    {
        string time = Clock(true);
        GUIStyle style = TextStyle(Mathf.RoundToInt(fontSize), TextAnchor.MiddleCenter, Color.white);
        float width = 180f;
        Rect area = new Rect(position.x, position.y, width, 42f);
        Clamp(area); area.position = position;
        if (Event.current.type == EventType.Repaint) { Fill(area, background); GUI.Label(area, time, style); }
        InputAndDrag(area);
    }
}
