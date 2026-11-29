using UnityEngine;

public static class CustomGameSettings
{
	private const string LanguageKey = "CUSTOM_LANGUAGE";
	private const string GraphicsPresetKey = "CUSTOM_GRAPHICS_PRESET";
	private const string ResolutionKey = "CUSTOM_RESOLUTION_PERCENT";
	private const string AntiAliasingKey = "CUSTOM_ANTIALIASING";
	private const string CoinBrightnessKey = "CUSTOM_COIN_BRIGHTNESS";
	private const string OnlyGlowKey = "CUSTOM_ONLY_COIN_GLOW";
	private const string FrameRateKey = "CUSTOM_FRAME_RATE";
	private const string SpeedModeKey = "CUSTOM_SPEED_MODE";
	private static float nextAutoSpeedChange;
	private static int lastAppliedQuality = -1;
	private static GraphicsPresetRuntime graphicsRuntime;
	private static DeviceTimerIdentifier deviceTimer;
	private static int autoSpeedIndex;
	private static readonly float[] autoSpeedValues = new float[] { 1f, 1.25f, 1.5f, 2f, 3f, 5f };

	public static void ApplyStartupSettings()
	{
		Localization localization = Localization.instance;
		string language = PlayerPrefs.GetString(LanguageKey, "en-US_locale");
		localization.currentLanguage = language;

		int quality = Mathf.Clamp(PlayerPrefs.GetInt(GraphicsPresetKey, 2), 0, 3);
		ApplyGraphics(quality);

		Application.targetFrameRate = PlayerPrefs.GetInt(FrameRateKey, 60);
		ApplySpeedMode();
		ApplyResolution();
		EnsureDeviceTimer();
	}

	private static void EnsureDeviceTimer()
	{
		if (deviceTimer != null) return;
		DeviceTimerIdentifier existing = Object.FindObjectOfType<DeviceTimerIdentifier>();
		if (existing != null) { deviceTimer = existing; return; }
		GameObject host = new GameObject("DeviceTimerIdentifier");
		Object.DontDestroyOnLoad(host);
		deviceTimer = host.AddComponent<DeviceTimerIdentifier>();
	}

	public static string CurrentLanguage
	{
		get
		{
			switch (PlayerPrefs.GetString(LanguageKey, "en-US_locale"))
			{
			case "pt-BR_locale": return "Português (Brasil)";
			case "es-MX_locale": return "Español (Latinoamérica)";
			default: return "English";
			}
		}
	}

	public static int GraphicsLevel
	{
		get { return Mathf.Clamp(PlayerPrefs.GetInt(GraphicsPresetKey, 2), 0, 3); }
	}

	private static int DefaultAA { get { return GraphicsLevel == 0 ? 4 : GraphicsLevel == 1 ? 2 : 0; } }
	private static int DefaultResolution { get { return GraphicsLevel >= 3 ? 70 : GraphicsLevel == 2 ? 85 : 100; } }

	private static void ApplyGraphics(int quality)
	{
		QualitySettings.SetQualityLevel(quality, true);
		lastAppliedQuality = quality;
		// Built-in Unity quality settings alone often do not affect imported scenes.
		// Force visibly distinct realtime settings in addition to the project presets.
		QualitySettings.shadowDistance = quality == 0 ? 150f : quality == 1 ? 65f : 0f;
		QualitySettings.lodBias = quality == 0 ? 2f : quality == 1 ? 1.25f : quality == 2 ? 0.7f : 0.35f;
		QualitySettings.pixelLightCount = quality == 0 ? 4 : quality == 1 ? 2 : 0;
		QualitySettings.shadows = quality >= 2 ? ShadowQuality.Disable : quality == 1 ? ShadowQuality.HardOnly : ShadowQuality.All;
		QualitySettings.softParticles = quality <= 1;
		Shader.globalMaximumLOD = quality == 0 ? 600 : quality == 1 ? 400 : quality == 2 ? 250 : 150;
		QualitySettings.antiAliasing = PlayerPrefs.GetInt(AntiAliasingKey, DefaultAA);
		QualitySettings.vSyncCount = 0;
		QualitySettings.masterTextureLimit = quality == 0 ? 0 : quality == 1 ? 0 : quality == 2 ? 1 : 2;
		QualitySettings.anisotropicFiltering = quality == 0 ? AnisotropicFiltering.ForceEnable : quality == 3 ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
		PlayerPrefs.SetInt("CUSTOM_GRAPHICS_APPLIED", quality);
		EnsureGraphicsRuntime();
		ApplySceneGraphics(quality);
	}

	private static void ApplySceneGraphics(int quality)
	{
		bool high = quality <= 1;
		Camera[] cameras = Object.FindObjectsOfType<Camera>();
		for (int i = 0; i < cameras.Length; i++)
		{
			Camera camera = cameras[i];
			if (camera == null || camera.GetComponent<UICamera>() != null) continue;
			camera.allowHDR = quality == 0;
			camera.allowMSAA = high;
			camera.useOcclusionCulling = true;
			// Avoid reducing a gameplay camera's original clipping range: tracks must remain visible.
			camera.depthTextureMode = quality <= 1 ? DepthTextureMode.Depth : DepthTextureMode.None;
		}
		Light[] lights = Object.FindObjectsOfType<Light>();
		for (int i = 0; i < lights.Length; i++)
		{
			if (lights[i] == null) continue;
			lights[i].shadows = quality >= 2 ? LightShadows.None : quality == 1 ? LightShadows.Hard : LightShadows.Soft;
		}
		GraphicsPresetRuntime.ApplySceneObjects(quality);
	}

	private static void EnsureGraphicsRuntime()
	{
		if (graphicsRuntime != null) return;
		GameObject host = new GameObject("GraphicsPresetRuntime");
		Object.DontDestroyOnLoad(host);
		graphicsRuntime = host.AddComponent<GraphicsPresetRuntime>();
	}

	// Cameras and lights can be recreated on scene transitions.
	public static void ReapplyGraphicsToScene()
	{
		ApplySceneGraphics(GraphicsLevel);
		ApplyResolution();
	}

	public static string CurrentGraphicsPreset
	{
		get
		{
			switch (PlayerPrefs.GetInt(GraphicsPresetKey, 2))
			{
			case 0: return "Ultra";
			case 1: return "High";
			case 3: return "Potato/Lite";
			default: return "Low";
			}
		}
	}

	public static bool GraphicsRestartRequired
	{
		get { return PlayerPrefs.GetInt(GraphicsPresetKey, 2) != QualitySettings.GetQualityLevel(); }
	}

	public static string CurrentResolution
	{
		get { return PlayerPrefs.GetInt(ResolutionKey, DefaultResolution) + "%"; }
	}

	public static string CurrentAntiAliasing
	{
		get
		{
			int value = PlayerPrefs.GetInt(AntiAliasingKey, DefaultAA);
			return value == 0 ? Translate("Off") : value + "x";
		}
	}

	public static string CurrentCoinBrightness
	{
		get { return PlayerPrefs.GetInt(CoinBrightnessKey, 100) + "%"; }
	}

	public static string CurrentOnlyGlow
	{
		get { return PlayerPrefs.GetInt(OnlyGlowKey, 0) == 0 ? Translate("Off") : Translate("On"); }
	}

	public static string CurrentFrameRate
	{
		get { return PlayerPrefs.GetInt(FrameRateKey, 60) + " FPS"; }
	}

	public static string CurrentSpeedMode
	{
		get { return PlayerPrefs.GetString(SpeedModeKey, "auto"); }
	}

	public static float SpeedModeMultiplier
	{
		get
		{
			string mode = CurrentSpeedMode;
			float multiplier;
			if (mode == "auto")
			{
				if (Time.unscaledTime >= nextAutoSpeedChange)
				{
					autoSpeedIndex = (autoSpeedIndex + 1) % autoSpeedValues.Length;
					nextAutoSpeedChange = Time.unscaledTime + 30f;
				}
				return autoSpeedValues[autoSpeedIndex];
			}
			if (float.TryParse(mode.Replace("x", string.Empty), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out multiplier)) return Mathf.Clamp(multiplier, 1f, 5f);
			return 1f;
		}
	}

	private static void ApplySpeedMode()
	{
		autoSpeedIndex = 0;
		nextAutoSpeedChange = Time.unscaledTime + 30f;
	}

	public static void SetLanguage(string value)
	{
		string language = "en-US_locale";
		if (value == "Português (Brasil)" || value == "Portugues (Brasil)") language = "pt-BR_locale";
		else if (value == "Español (Latinoamérica)" || value == "Espanol (Latinoamerica)") language = "es-MX_locale";
		PlayerPrefs.SetString(LanguageKey, language);
		PlayerPrefs.Save();
		Localization.instance.currentLanguage = language;
	}

	public static void SetGraphicsPreset(string value)
	{
		int quality = 2;
		if (value == "Ultra") quality = 0;
		else if (value == "High") quality = 1;
		else if (value == "Potato/Lite") quality = 3;
		PlayerPrefs.SetInt(GraphicsPresetKey, quality);
		// Selecting a preset restores its recommended defaults. Manual controls can override them afterwards.
		PlayerPrefs.DeleteKey(AntiAliasingKey);
		PlayerPrefs.DeleteKey(ResolutionKey);
		PlayerPrefs.Save();
		ApplyGraphics(quality);
		ApplyResolution();
	}

	public static void SetResolution(string value)
	{
		int percent;
		if (!int.TryParse(value.Replace("%", string.Empty), out percent)) return;
		PlayerPrefs.SetInt(ResolutionKey, Mathf.Clamp(percent, 70, 100));
		PlayerPrefs.Save();
		ApplyResolution();
	}

	private static void ApplyResolution()
	{
		float scale = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionKey, DefaultResolution), 70, 100) / 100f;
		Camera[] cameras = Object.FindObjectsOfType<Camera>();
		if (cameras != null)
		{
			for (int i = 0; i < cameras.Length; i++)
				cameras[i].allowDynamicResolution = cameras[i].GetComponent<UICamera>() == null;
		}
		ScalableBufferManager.ResizeBuffers(scale, scale);
	}

	public static void SetAntiAliasing(string value)
	{
		int samples = 0;
		if (value.IndexOf("2", System.StringComparison.Ordinal) >= 0) samples = 2;
		else if (value.IndexOf("4", System.StringComparison.Ordinal) >= 0) samples = 4;
		else if (value.IndexOf("8", System.StringComparison.Ordinal) >= 0) samples = 8;
		PlayerPrefs.SetInt(AntiAliasingKey, samples);
		PlayerPrefs.Save();
		QualitySettings.antiAliasing = samples;
	}

	public static void SetCoinBrightness(string value)
	{
		int percent;
		if (!int.TryParse(value.Replace("%", string.Empty), out percent)) return;
		PlayerPrefs.SetInt(CoinBrightnessKey, Mathf.Clamp(percent, 50, 150));
		PlayerPrefs.Save();
		RefreshCoinVisuals();
	}

	public static void SetOnlyGlow(string value)
	{
		PlayerPrefs.SetInt(OnlyGlowKey, value == Translate("On") ? 1 : 0);
		PlayerPrefs.Save();
		RefreshCoinVisuals();
	}

	public static void SetFrameRate(string value)
	{
		int rate;
		if (!int.TryParse(value.Replace(" FPS", string.Empty), out rate)) return;
		if (rate != 30 && rate != 60 && rate != 120) return;
		PlayerPrefs.SetInt(FrameRateKey, rate);
		PlayerPrefs.Save();
		Application.targetFrameRate = rate;
	}

	public static void SetSpeedMode(string value)
	{
		if (value != "1x" && value != "1.25x" && value != "1.5x" && value != "2x" && value != "3x" && value != "5x" && value != "auto") return;
		PlayerPrefs.SetString(SpeedModeKey, value);
		PlayerPrefs.Save();
		ApplySpeedMode();
	}

	public static void RefreshCoinVisuals()
	{
		Coin[] coins = Object.FindObjectsOfType<Coin>();
		if (coins == null) return;
		for (int i = 0; i < coins.Length; i++) coins[i].ApplyVisualSettings();
	}

	public static string Translate(string english)
	{
		return Localization.instance.Get(english);
	}
}
