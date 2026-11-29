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

	public static void ApplyStartupSettings()
	{
		Localization localization = Localization.instance;
		string language = PlayerPrefs.GetString(LanguageKey, "en-US_locale");
		localization.currentLanguage = language;

		int quality = Mathf.Clamp(PlayerPrefs.GetInt(GraphicsPresetKey, 2), 0, 3);
		QualitySettings.SetQualityLevel(quality, true);
		PlayerPrefs.SetInt("CUSTOM_GRAPHICS_APPLIED", quality);
		QualitySettings.antiAliasing = PlayerPrefs.GetInt(AntiAliasingKey, 0);

		Application.targetFrameRate = PlayerPrefs.GetInt(FrameRateKey, 60);
		ApplyResolution();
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
		get { return PlayerPrefs.GetInt(ResolutionKey, 100) + "%"; }
	}

	public static string CurrentAntiAliasing
	{
		get
		{
			int value = PlayerPrefs.GetInt(AntiAliasingKey, 0);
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

	public static void SetLanguage(string value)
	{
		string language = "en-US_locale";
		if (value == "Português (Brasil)") language = "pt-BR_locale";
		else if (value == "Español (Latinoamérica)") language = "es-MX_locale";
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
		PlayerPrefs.Save();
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
		float scale = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionKey, 100), 70, 100) / 100f;
		Camera[] cameras = Object.FindObjectsOfType(typeof(Camera)) as Camera[];
		if (cameras != null)
		{
			for (int i = 0; i < cameras.Length; i++) cameras[i].allowDynamicResolution = true;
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

	public static void RefreshCoinVisuals()
	{
		Coin[] coins = Object.FindObjectsOfType(typeof(Coin)) as Coin[];
		if (coins == null) return;
		for (int i = 0; i < coins.Length; i++) coins[i].ApplyVisualSettings();
	}

	public static string Translate(string english)
	{
		string lang = PlayerPrefs.GetString(LanguageKey, "en-US_locale");
		if (lang == "pt-BR_locale")
		{
			switch (english)
			{
			case "Language": return "Idioma";
			case "Graphics": return "Gráficos";
			case "Coin brightness": return "Brilho das moedas";
			case "Only coin glow": return "Somente brilho das moedas";
			case "Resolution": return "Resolução";
			case "Anti-aliasing": return "Anti-serrilhamento";
			case "Frame rate": return "Taxa de quadros";
			case "Restart required": return "Requer reinício";
			case "Advanced settings": return "Configurações avançadas";
			case "On": return "Ligado";
			case "Off": return "Desligado";
			}
		}
		else if (lang == "es-MX_locale")
		{
			switch (english)
			{
			case "Language": return "Idioma";
			case "Graphics": return "Gráficos";
			case "Coin brightness": return "Brillo de monedas";
			case "Only coin glow": return "Solo brillo de monedas";
			case "Resolution": return "Resolución";
			case "Anti-aliasing": return "Antialiasing";
			case "Frame rate": return "Fotogramas por segundo";
			case "Restart required": return "Requiere reiniciar";
			case "Advanced settings": return "Configuración avanzada";
			case "On": return "Activado";
			case "Off": return "Desactivado";
			}
		}
		return english;
	}
}
