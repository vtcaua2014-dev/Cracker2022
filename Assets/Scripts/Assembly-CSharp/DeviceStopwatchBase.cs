using System;
using System.Diagnostics;
using UnityEngine;

public abstract class DeviceStopwatchBase : MonoBehaviour
{
    public Font timerFont;
    protected readonly Stopwatch watch = new Stopwatch();
    protected Vector2 position = new Vector2(20, 90);
    protected Texture2D texture;
    private bool pressing, dragging;
    private int fingerId = -1;
    private Rect inputArea;
    private readonly System.Collections.Generic.Dictionary<int, GUIStyle> styles = new System.Collections.Generic.Dictionary<int, GUIStyle>();
    private long displayedTick = -1;
    private string displayedClock = "00:00.000";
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
        long tick = watch.ElapsedMilliseconds / (centiseconds ? 10 : 1);
        if (tick == displayedTick) return displayedClock;
        displayedTick = tick;
        TimeSpan t = watch.Elapsed;
        displayedClock = (t.TotalHours >= 1 ? ((long)t.TotalHours).ToString("00") + ":" : "") +
            t.Minutes.ToString("00") + ":" + t.Seconds.ToString("00") +
            (centiseconds ? ":" + (t.Milliseconds / 10).ToString("00") : "." + t.Milliseconds.ToString("000"));
        return displayedClock;
    }

    protected void InputAndDrag(Rect area)
    {
        inputArea = area;
    }

    protected virtual void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) ResetTimer();
        else if (Input.GetKeyDown(KeyCode.Q)) ToggleTimer();
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 point = new Vector2(touch.position.x, Screen.height - touch.position.y);
                if (!pressing && touch.phase == TouchPhase.Began && inputArea.Contains(point))
                { fingerId = touch.fingerId; BeginPress(point); }
                if (!pressing || touch.fingerId != fingerId) continue;
                if (touch.phase == TouchPhase.Canceled) CancelPress();
                else if (touch.phase == TouchPhase.Ended) EndPress();
                else MovePress(point);
            }
            return;
        }
        if (fingerId >= 0) { CancelPress(); return; }
        if (Application.isMobilePlatform) return;
        Vector2 mouse = Input.mousePosition;
        mouse.y = Screen.height - mouse.y;
        if (Input.GetMouseButtonDown(0) && inputArea.Contains(mouse)) BeginPress(mouse);
        if (pressing && Input.GetMouseButton(0)) MovePress(mouse);
        if (pressing && Input.GetMouseButtonUp(0)) EndPress();
    }

    private void BeginPress(Vector2 point)
    { pressing = true; dragging = false; down = point; original = position; }
    private void MovePress(Vector2 point)
    {
        Vector2 delta = point - down;
        if (delta.sqrMagnitude > 16f) dragging = true;
        if (dragging) { position = original + delta; Clamp(inputArea); }
    }
    private void EndPress() { if (!dragging) Tap(); CancelPress(); }
    private void CancelPress() { pressing = dragging = false; fingerId = -1; }
    protected virtual void OnDisable() { CancelPress(); }

    private void ToggleTimer()
    {
        if (watch.IsRunning) watch.Stop();
        else watch.Start();
    }

    private void ResetTimer()
    {
        watch.Reset();
        displayedTick = -1;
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
        GUIStyle style;
        if (!styles.TryGetValue(size, out style))
        { style = new GUIStyle(GUI.skin.label); styles.Add(size, style); }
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

    protected virtual void OnApplicationFocus(bool focused) { if (!focused) CancelPress(); }
    protected virtual void OnDestroy() { watch.Stop(); if (texture != null) Destroy(texture); }
}
