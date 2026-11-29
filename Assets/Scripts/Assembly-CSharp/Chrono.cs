using System;
using UnityEngine;

// Compact stopwatch display inspired by Chrono 4's digital timer layout.
// The Android APK itself is not loaded; this remains a native Unity component.
public sealed class Chrono : DeviceStopwatchBase
{
	public Color digitColor = Color.white;
	public Color backgroundColor = new Color(0.035f, 0.045f, 0.06f, 0.92f);
	public Color accentColor = new Color(0.25f, 0.9f, 0.55f, 1f);
	public float scale = 1f;
	public bool showMilliseconds = true;

	private long displayedCentisecond = -1;
	private string displayedTime = "00:00.00";

	protected override void Awake()
	{
		base.Awake();
		position = new Vector2(20f, 100f);
	}

	private void OnGUI()
	{
		TimeSpan elapsed = watch.Elapsed;
		float width = elapsed.TotalHours >= 1 ? 188f * scale : 160f * scale;
		float height = showMilliseconds ? 54f * scale : 48f * scale;
		Rect area = new Rect(position.x, position.y, width, height);
		Clamp(area);
		area.position = position;
		InputAndDrag(area);

		if (Event.current.type != EventType.Repaint) return;

		// Layered rectangles give the compact timer a card-like finish without
		// introducing textures, shaders, or changes to stopwatch input/state.
		Fill(new Rect(area.x + 2f * scale, area.y + 3f * scale, width, height), new Color(0f, 0f, 0f, 0.42f));
		Fill(area, new Color(0.16f, 0.19f, 0.23f, 0.96f));
		Fill(new Rect(area.x + scale, area.y + scale, width - 2f * scale, height - 2f * scale), backgroundColor);
		Fill(new Rect(area.x + scale, area.y + scale, width - 2f * scale, 1f * scale), new Color(1f, 1f, 1f, 0.18f));
		Fill(new Rect(area.x + scale, area.y + height - 2f * scale, width - 2f * scale, scale), new Color(0f, 0f, 0f, 0.3f));
		Fill(new Rect(area.x + scale, area.y + scale, 3f * scale, height - 2f * scale), accentColor);
		Color stateColor = watch.IsRunning ? accentColor : new Color(0.66f, 0.72f, 0.78f);
		Fill(new Rect(area.x + 9f * scale, area.y + 17f * scale, width - 18f * scale, scale), new Color(1f, 1f, 1f, 0.1f));
		GUI.Label(new Rect(area.x + 10f * scale, area.y + 2f * scale, width - 18f * scale, 14f * scale),
			"CHRONO", TextStyle(Mathf.RoundToInt(9f * scale), TextAnchor.MiddleLeft, stateColor));
		GUI.Label(new Rect(area.x + 8f * scale, area.y + 15f * scale, width - 15f * scale, height - 17f * scale),
			GetDisplayTime(elapsed), TextStyle(Mathf.RoundToInt(25f * scale), TextAnchor.MiddleCenter, digitColor));
	}

	private string GetDisplayTime(TimeSpan elapsed)
	{
		long centisecond = watch.ElapsedMilliseconds / 10L;
		if (centisecond == displayedCentisecond) return displayedTime;

		displayedCentisecond = centisecond;
		string hours = elapsed.TotalHours >= 1 ? ((long)elapsed.TotalHours).ToString("00") + ":" : string.Empty;
		displayedTime = hours + elapsed.Minutes.ToString("00") + ":" + elapsed.Seconds.ToString("00");
		if (showMilliseconds) displayedTime += "." + (elapsed.Milliseconds / 10).ToString("00");
		return displayedTime;
	}
}
