using UnityEngine;

/// <summary>A small draggable stopwatch overlay for the iOS game.</summary>
public sealed class MovableStopwatchOverlay : MonoBehaviour
{
	private const float PanelWidth = 164f;
	private const float PanelHeight = 52f;
	private const float DoubleTapSeconds = 0.28f;
	private const string PositionXKey = "VT14_TIMER_X";
	private const string PositionYKey = "VT14_TIMER_Y";

	private static MovableStopwatchOverlay instance;
	private Rect panelRect;
	private GUIStyle boxStyle;
	private GUIStyle labelStyle;
	private bool running;
	private float startedAt;
	private float elapsed;
	private float lastTapAt = -1000f;
	private bool pointerActive;
	private bool pointerMoved;
	private int activeFingerId = -1;
	private Vector2 pointerStart;
	private Vector2 panelStart;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void CreateOverlay()
	{
		if (instance != null) return;
		GameObject overlayObject = new GameObject("Movable Stopwatch Overlay");
		DontDestroyOnLoad(overlayObject);
		instance = overlayObject.AddComponent<MovableStopwatchOverlay>();
	}

	private void Awake()
	{
		if (instance != null && instance != this)
		{
			Destroy(gameObject);
			return;
		}
		instance = this;
		float scale = Mathf.Max(1f, Screen.width / 390f);
		float x = PlayerPrefs.GetFloat(PositionXKey, Screen.width - PanelWidth * scale - 20f);
		float y = PlayerPrefs.GetFloat(PositionYKey, Screen.height - Screen.safeArea.yMax + 70f * scale);
		panelRect = new Rect(x, y, PanelWidth * scale, PanelHeight * scale);
		ClampPanelToScreen();
	}

	private void Update()
	{
		if (Input.touchCount > 0)
		{
			Touch touch = Input.GetTouch(0);
			Vector2 guiPosition = new Vector2(touch.position.x, Screen.height - touch.position.y);
			if (touch.phase == TouchPhase.Began) PointerDown(guiPosition, touch.fingerId);
			else if (touch.fingerId == activeFingerId && touch.phase == TouchPhase.Moved) PointerMove(guiPosition);
			else if (touch.fingerId == activeFingerId && (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)) PointerUp();
			return;
		}

#if UNITY_EDITOR
		Vector2 mousePosition = Input.mousePosition;
		mousePosition.y = Screen.height - mousePosition.y;
		if (Input.GetMouseButtonDown(0)) PointerDown(mousePosition, -1);
		else if (pointerActive && Input.GetMouseButton(0)) PointerMove(mousePosition);
		else if (pointerActive && Input.GetMouseButtonUp(0)) PointerUp();
#endif
	}

	private void PointerDown(Vector2 position, int fingerId)
	{
		if (!panelRect.Contains(position)) return;
		pointerActive = true;
		pointerMoved = false;
		activeFingerId = fingerId;
		pointerStart = position;
		panelStart = panelRect.position;
	}

	private void PointerMove(Vector2 position)
	{
		Vector2 delta = position - pointerStart;
		if (delta.sqrMagnitude > 16f) pointerMoved = true;
		if (!pointerMoved) return;
		panelRect.position = panelStart + delta;
		ClampPanelToScreen();
	}

	private void PointerUp()
	{
		if (!pointerActive) return;
		if (pointerMoved)
		{
			PlayerPrefs.SetFloat(PositionXKey, panelRect.x);
			PlayerPrefs.SetFloat(PositionYKey, panelRect.y);
			PlayerPrefs.Save();
		}
		else HandleTap(Time.realtimeSinceStartup);
		pointerActive = false;
		activeFingerId = -1;
	}

	private void HandleTap(float now)
	{
		if (now - lastTapAt <= DoubleTapSeconds)
		{
			running = false;
			elapsed = 0f;
			lastTapAt = -1000f;
			return;
		}

		lastTapAt = now;
		if (running)
		{
			elapsed += now - startedAt;
			running = false;
		}
		else
		{
			startedAt = now;
			running = true;
		}
	}

	private void OnGUI()
	{
		EnsureStyles();
		int previousDepth = GUI.depth;
		Color previousColor = GUI.color;
		GUI.depth = -1000;
		GUI.Box(panelRect, GUIContent.none, boxStyle);
		GUI.color = running ? new Color(0f, 0.8f, 0.21f, 1f) : new Color(0.68f, 0.68f, 0.68f, 1f);
		GUI.Label(new Rect(panelRect.x + 8f, panelRect.y + 3f, panelRect.width - 16f, panelRect.height - 6f), FormatTime(CurrentElapsed()), labelStyle);
		GUI.color = previousColor;
		GUI.depth = previousDepth;
	}

	private void EnsureStyles()
	{
		if (boxStyle != null) return;
		boxStyle = new GUIStyle(GUI.skin.box);
		boxStyle.normal.background = MakeBackgroundTexture();
		boxStyle.border = new RectOffset(8, 8, 8, 8);
		boxStyle.padding = new RectOffset(4, 4, 2, 2);

		labelStyle = new GUIStyle(GUI.skin.label);
		labelStyle.alignment = TextAnchor.MiddleCenter;
		labelStyle.fontStyle = FontStyle.Bold;
		labelStyle.fontSize = Mathf.RoundToInt(30f * Mathf.Max(1f, Screen.width / 390f));
		labelStyle.normal.textColor = Color.white;
	}

	private static Texture2D MakeBackgroundTexture()
	{
		Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
		texture.SetPixel(0, 0, new Color(0.035f, 0.035f, 0.035f, 0.94f));
		texture.Apply();
		return texture;
	}

	private float CurrentElapsed()
	{
		return elapsed + (running ? Time.realtimeSinceStartup - startedAt : 0f);
	}

	private static string FormatTime(float time)
	{
		int centiseconds = Mathf.Max(0, Mathf.FloorToInt(time * 100f));
		int minutes = centiseconds / 6000;
		int seconds = centiseconds / 100 % 60;
		int fraction = centiseconds % 100;
		return minutes > 0
			? string.Format("{0}:{1:00}.{2:00}", minutes, seconds, fraction)
			: string.Format("{0}.{1:00}", seconds, fraction);
	}

	private void ClampPanelToScreen()
	{
		panelRect.x = Mathf.Clamp(panelRect.x, 0f, Mathf.Max(0f, Screen.width - panelRect.width));
		panelRect.y = Mathf.Clamp(panelRect.y, Screen.height - Screen.safeArea.yMax + 8f, Mathf.Max(Screen.height - Screen.safeArea.yMax + 8f, Screen.height - Screen.safeArea.yMin - panelRect.height));
	}

	private void OnDestroy()
	{
		if (instance == this) instance = null;
	}
}
