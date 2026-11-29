using System;
using System.Diagnostics;
using UnityEngine;

// Selects one timer based on the runtime OS, never the Unity Editor build target.
public sealed class DeviceTimerIdentifier : MonoBehaviour
{
    private void Awake()
    {
        if (FindObjectsOfType<DeviceTimerIdentifier>().Length > 1) { Destroy(gameObject); return; }
        RuntimePlatform platform = Application.platform;
        if (platform == RuntimePlatform.IPhonePlayer)
            gameObject.AddComponent<LiveSplitTimer>();
        else if (platform == RuntimePlatform.Android)
            gameObject.AddComponent<FloatingStopwatch>();
        else if (platform == RuntimePlatform.WindowsPlayer || platform == RuntimePlatform.WindowsEditor)
            gameObject.AddComponent<Chrono>();
        else
            UnityEngine.Debug.Log("DeviceTimerIdentifier: no timer assigned for " + platform);
    }
}

// All timers use monotonic elapsed time and the same tap/double-tap/drag semantics.
public abstract class DeviceStopwatchBase : MonoBehaviour
{
    public Font timerFont;
    protected readonly Stopwatch watch = new Stopwatch();
    protected Vector2 position = new Vector2(20, 90);
    protected Texture2D texture;
    private bool pressing, dragging;
    private Vector2 down, original;
    private double lastTap = double.NegativeInfinity;

    protected virtual void Awake()
    {
        texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
    }

    protected string Clock(bool centiseconds)
    {
        TimeSpan t = watch.Elapsed;
        string prefix = t.TotalHours >= 1 ? ((long)t.TotalHours).ToString("00") + ":" : "";
        return prefix + t.Minutes.ToString("00") + ":" + t.Seconds.ToString("00") +
            (centiseconds ? ":" + (t.Milliseconds / 10).ToString("00") : "." + t.Milliseconds.ToString("000"));
    }

    protected void InputAndDrag(Rect area)
    {
        Event e = Event.current;
        if (e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition))
        {
            pressing = true; dragging = false; down = e.mousePosition; original = position; e.Use();
        }
        else if (e.type == EventType.MouseDrag && pressing)
        {
            Vector2 delta = e.mousePosition - down;
            if (delta.sqrMagnitude > 16f) dragging = true;
            if (dragging)
            {
                position = original + delta;
                position.x = Mathf.Clamp(position.x, 0, Mathf.Max(0, Screen.width - area.width));
                position.y = Mathf.Clamp(position.y, 0, Mathf.Max(0, Screen.height - area.height));
            }
            e.Use();
        }
        else if (e.type == EventType.MouseUp && pressing)
        {
            pressing = false;
            if (!dragging) Tap();
            dragging = false; e.Use();
        }
    }

    // Q toggles the timer; R resets it. Shared by LiveSplit, FS and Chrono.
    // KeyDown avoids repeating the action every rendered frame while a key is held.
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
            ToggleTimer();
        if (Input.GetKeyDown(KeyCode.R))
            ResetTimer();
    }

    private void ToggleTimer()
    {
        if (watch.IsRunning) watch.Stop();
        else watch.Start();
    }

    private void ResetTimer()
    {
        watch.Reset();
        lastTap = double.NegativeInfinity;
    }

    private void Tap()
    {
        double now = (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
        if (now - lastTap <= 0.28) { ResetTimer(); return; }
        lastTap = now;
        ToggleTimer();
    }

    protected GUIStyle TextStyle(int size, TextAnchor alignment, Color color)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.font = timerFont;
        style.fontSize = size;
        style.fontStyle = FontStyle.Bold;
        style.alignment = alignment;
        style.normal.textColor = color;
        return style;
    }

    protected void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, texture);
        GUI.color = previous;
    }

    protected void Clamp(Rect area)
    {
        position.x = Mathf.Clamp(position.x, 0, Mathf.Max(0, Screen.width - area.width));
        position.y = Mathf.Clamp(position.y, 0, Mathf.Max(0, Screen.height - area.height));
    }

    protected virtual void OnApplicationFocus(bool focused) { if (!focused) { pressing = false; dragging = false; } }
    protected virtual void OnDestroy() { watch.Stop(); if (texture != null) Destroy(texture); }
}

// iOS: LiveSplit-style split timer with a dark panel and prominent green digits.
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

// Android: original floating stopwatch layout, with a draggable translucent teal panel.
public sealed class FloatingStopwatch : DeviceStopwatchBase
{
    public float fontSize = 25f;
    public Color background = new Color(0.18f, 0.62f, 0.53f, 0.78f);
    protected override void Awake() { base.Awake(); position = new Vector2(20, 80); }
    private void OnGUI()
    {
        string time = Clock(true);
        GUIStyle style = TextStyle(Mathf.RoundToInt(fontSize), TextAnchor.MiddleCenter, Color.white);
        float width = Mathf.Max(120f, style.CalcSize(new GUIContent(time)).x + 18f);
        Rect area = new Rect(position.x, position.y, width, 42f);
        Clamp(area); area.position = position;
        if (Event.current.type == EventType.Repaint) { Fill(area, background); GUI.Label(area, time, style); }
        InputAndDrag(area);
    }
}

// Windows: original three black digit tiles and optional millisecond row.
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
        string[] digits = { ((long)t.TotalHours).ToString("00"), t.Minutes.ToString("00"), t.Seconds.ToString("00") };
        if (Event.current.type == EventType.Repaint)
        {
            GUIStyle style = TextStyle(Mathf.RoundToInt(23f * scale), TextAnchor.MiddleCenter, digitColor);
            for (int i = 0; i < 3; i++)
            {
                Rect tile = new Rect(position.x + i * (w + gap), position.y, w, h);
                Fill(tile, backgroundColor); GUI.Label(tile, digits[i], style);
            }
            if (showMilliseconds)
                GUI.Label(new Rect(position.x, position.y + h, area.width, 18f * scale),
                    t.Milliseconds.ToString("000"), TextStyle(Mathf.RoundToInt(13f * scale), TextAnchor.MiddleRight, digitColor));
        }
        InputAndDrag(area);
    }
}
