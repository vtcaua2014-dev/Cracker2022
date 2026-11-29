using UnityEngine;

public class SettingsAdvancedOption : MonoBehaviour
{
	private string settingId;
	private string title;
	private UILabel label;
	private bool ignoreInitialSelection = true;

	public void Initialize(string id, string rowTitle, UILabel rowLabel)
	{
		settingId = id;
		title = rowTitle;
		label = rowLabel;
	}

	public void OnOptionChosen(string value)
	{
		if (ignoreInitialSelection)
		{
			ignoreInitialSelection = false;
			RefreshCurrent();
			return;
		}
		switch (settingId)
		{
		case "language": CustomGameSettings.SetLanguage(value); break;
		case "graphics": CustomGameSettings.SetGraphicsPreset(value); break;
		case "resolution": CustomGameSettings.SetResolution(value); break;
		case "aa": CustomGameSettings.SetAntiAliasing(value); break;
		case "brightness": CustomGameSettings.SetCoinBrightness(value); break;
		case "onlyGlow": CustomGameSettings.SetOnlyGlow(value); break;
		case "fps": CustomGameSettings.SetFrameRate(value); break;
		case "speed": CustomGameSettings.SetSpeedMode(value); break;
		}

		if (settingId == "language")
		{
			AdvancedSettingsPanel panel = Object.FindObjectOfType(typeof(AdvancedSettingsPanel)) as AdvancedSettingsPanel;
			if (panel != null) panel.RefreshAllOptions();
		}
		else RefreshCurrent();
	}

	public void RefreshCurrent()
	{
		UIPopupList popup = GetComponent<UIPopupList>();
		if (popup != null && (settingId == "onlyGlow" || settingId == "aa"))
		{
			string current = GetCurrentValue();
			popup.eventReceiver = null;
			popup.items.Clear();
			if (settingId == "onlyGlow")
			{
				popup.items.Add(CustomGameSettings.Translate("Off"));
				popup.items.Add(CustomGameSettings.Translate("On"));
			}
			else
			{
				popup.items.Add(CustomGameSettings.Translate("Off"));
				popup.items.Add("2x");
				popup.items.Add("4x");
				popup.items.Add("8x");
			}
			popup.selection = current;
			popup.eventReceiver = gameObject;
		}
		if (label != null) label.text = BuildLabel(GetCurrentValue());
	}

	private string GetCurrentValue()
	{
		switch (settingId)
		{
		case "language": return CustomGameSettings.CurrentLanguage;
		case "graphics": return CustomGameSettings.CurrentGraphicsPreset;
		case "resolution": return CustomGameSettings.CurrentResolution;
		case "aa": return CustomGameSettings.CurrentAntiAliasing;
		case "brightness": return CustomGameSettings.CurrentCoinBrightness;
		case "onlyGlow": return CustomGameSettings.CurrentOnlyGlow;
		case "fps": return CustomGameSettings.CurrentFrameRate;
		case "speed": return CustomGameSettings.CurrentSpeedMode;
		default: return string.Empty;
		}
	}

	public string BuildLabel(string selected)
	{
		string value = selected;
		if (settingId == "language") value = selected;
		else if (settingId == "graphics" || settingId == "aa" || settingId == "onlyGlow") value = CustomGameSettings.Translate(selected);

		string result = CustomGameSettings.Translate(title) + "\n" + value;
		if (settingId == "graphics" && CustomGameSettings.GraphicsRestartRequired)
			result += " — " + CustomGameSettings.Translate("Restart required");
		return result;
	}
}
