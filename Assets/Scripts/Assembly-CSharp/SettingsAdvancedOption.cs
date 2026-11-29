using UnityEngine;

public class SettingsAdvancedOption : MonoBehaviour
{
	private string settingId;
	private string title;
	private UILabel label;

	public void Initialize(string id, string rowTitle, UILabel rowLabel)
	{
		settingId = id;
		title = rowTitle;
		label = rowLabel;
	}

	public void OnOptionChosen(string value)
	{
		switch (settingId)
		{
		case "language": CustomGameSettings.SetLanguage(value); break;
		case "graphics":
			foreach (string preset in new string[] { "Potato/Lite", "Low", "High", "Ultra" })
				if (value == CustomGameSettings.Translate(preset)) { CustomGameSettings.SetGraphicsPreset(preset); break; }
			break;
		case "resolution": CustomGameSettings.SetResolution(value); break;
		case "aa": CustomGameSettings.SetAntiAliasing(value); break;
		case "brightness": CustomGameSettings.SetCoinBrightness(value); break;
		case "onlyGlow": CustomGameSettings.SetOnlyGlow(value); break;
		case "fps": CustomGameSettings.SetFrameRate(value); break;
		case "speed": CustomGameSettings.SetSpeedMode(value == CustomGameSettings.Translate("auto") ? "auto" : value); break;
		}

		if (settingId == "language" || settingId == "graphics")
		{
			AdvancedSettingsPanel panel = Object.FindObjectOfType(typeof(AdvancedSettingsPanel)) as AdvancedSettingsPanel;
			if (panel != null) panel.RefreshAllOptions();
		}
		else RefreshCurrent();
	}

	public void RefreshCurrent()
	{
		UIPopupList popup = GetComponent<UIPopupList>();
		if (popup != null)
		{
			string current = GetCurrentValue();
			popup.eventReceiver = null;
			if (settingId == "graphics" || settingId == "speed")
			{
				popup.items.Clear();
				string[] values = settingId == "graphics" ? new string[] { "Potato/Lite", "Low", "High", "Ultra" } : new string[] { "1x", "1.25x", "1.5x", "2x", "3x", "5x", "auto" };
				foreach (string value in values) popup.items.Add(CustomGameSettings.Translate(value));
				current = CustomGameSettings.Translate(current);
			}
			else if (settingId == "onlyGlow")
			{
				popup.items.Clear();
				popup.items.Add(CustomGameSettings.Translate("Off"));
				popup.items.Add(CustomGameSettings.Translate("On"));
			}
			else if (settingId == "aa")
			{
				popup.items.Clear();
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
		else if (settingId == "graphics" || settingId == "aa" || settingId == "onlyGlow" || settingId == "speed") value = CustomGameSettings.Translate(selected);

		string result = CustomGameSettings.Translate(title) + "\n" + value;
		if (settingId == "graphics" && CustomGameSettings.GraphicsRestartRequired)
			result += " — " + CustomGameSettings.Translate("Restart required");
		return result;
	}
}
