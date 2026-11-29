using UnityEngine;

public class AdvancedSettingsPanel : MonoBehaviour
{
	private class Option
	{
		public string id;
		public string title;
		public string[] values;
		public string selected;
		public int icon;
	}

	private void Start()
	{
		Transform gridTransform = transform.Find("4Grid");
		if (gridTransform == null) return;
		UIGrid grid = gridTransform.GetComponent<UIGrid>();
		Transform sourceTransform = gridTransform.Find("1 Sound");
		if (grid == null || sourceTransform == null) return;

		GameObject source = sourceTransform.gameObject;
		Texture2D iconTexture = Resources.Load("settings_icons", typeof(Texture2D)) as Texture2D;
		if (iconTexture == null) Debug.LogWarning("Advanced settings icons are missing.");

		for (int i = gridTransform.childCount - 1; i >= 0; i--)
		{
			Transform child = gridTransform.GetChild(i);
			if (child != sourceTransform)
			{
				child.gameObject.SetActive(false);
				NGUITools.Destroy(child.gameObject);
			}
		}
		grid.arrangement = UIGrid.Arrangement.Vertical;
		grid.maxPerLine = 0;
		grid.cellWidth = 260f;
		grid.cellHeight = 43f;
		Vector3 gridPos = gridTransform.localPosition;
		gridTransform.localPosition = new Vector3(-92f, gridPos.y, gridPos.z);

		Option[] options = new Option[]
		{
			new Option { id = "language", title = "Language", values = new string[] { "English", "Português (Brasil)", "Español (Latinoamérica)" }, selected = CustomGameSettings.CurrentLanguage, icon = 0 },
			new Option { id = "graphics", title = "Graphics", values = new string[] { "Potato/Lite", "Low", "High", "Ultra" }, selected = CustomGameSettings.CurrentGraphicsPreset, icon = 1 },
			new Option { id = "brightness", title = "Coin brightness", values = new string[] { "50%", "75%", "100%", "125%", "150%" }, selected = CustomGameSettings.CurrentCoinBrightness, icon = 2 },
			new Option { id = "onlyGlow", title = "Only coin glow", values = new string[] { CustomGameSettings.Translate("Off"), CustomGameSettings.Translate("On") }, selected = CustomGameSettings.CurrentOnlyGlow, icon = 3 },
			new Option { id = "resolution", title = "Resolution", values = new string[] { "70%", "75%", "80%", "85%", "90%", "95%", "100%" }, selected = CustomGameSettings.CurrentResolution, icon = 4 },
			new Option { id = "aa", title = "Anti-aliasing", values = new string[] { CustomGameSettings.Translate("Off"), "2x", "4x", "8x" }, selected = CustomGameSettings.CurrentAntiAliasing, icon = 5 },
			new Option { id = "fps", title = "Frame rate", values = new string[] { "30 FPS", "60 FPS", "120 FPS" }, selected = CustomGameSettings.CurrentFrameRate, icon = 6 },
			new Option { id = "speed", title = "Speed Mode", values = new string[] { "1x", "1.25x", "1.5x", "2x", "3x", "5x", "auto" }, selected = CustomGameSettings.CurrentSpeedMode, icon = 7 }
		};

		for (int i = 0; i < options.Length; i++) AddOption(gridTransform, source, options[i], iconTexture);
		source.SetActive(false);
		grid.repositionNow = true;
		Transform titleTransform = transform.Find("3Title");
		if (titleTransform != null)
		{
			UILabel titleLabel = titleTransform.GetComponent<UILabel>();
			if (titleLabel != null) titleLabel.text = "Settings";
		}
		if (Localization.instance != null) Localization.instance.ApplyToAllLabels();
	}

	private void AddOption(Transform grid, GameObject source, Option option, Texture2D iconTexture)
	{
		GameObject row = NGUITools.AddChild(grid.gameObject, source);
		row.name = option.icon.ToString("00") + " " + option.title;
		row.transform.localScale = new Vector3(0.85f, 0.62f, 1f);
		SoundButton oldSoundButton = row.GetComponent<SoundButton>();
		if (oldSoundButton != null) oldSoundButton.enabled = false;

		Transform buttonTransform = row.transform.Find("Button");
		if (buttonTransform == null) return;
		GameObject button = buttonTransform.gameObject;
		UIButtonMessage[] messages = button.GetComponents<UIButtonMessage>();
		for (int i = 0; i < messages.Length; i++) messages[i].enabled = false;
		Transform labelTransform = buttonTransform.Find("Title");
		UILabel label = labelTransform != null ? labelTransform.GetComponent<UILabel>() : null;
		if (label == null) return;
		foreach (UILabel other in row.GetComponentsInChildren<UILabel>(true))
			if (other != label) other.gameObject.SetActive(false);
		Transform slash = buttonTransform.Find("IconOff");
		if (slash != null) slash.gameObject.SetActive(false);
		label.transform.localPosition = new Vector3(40f, 0f, -1f);
		label.transform.localScale = new Vector3(14f, 22f, 1f);
		if (label == null) return;
		label.maxLineCount = 2;

		Transform iconTransform = buttonTransform.Find("Icon");
		if (iconTransform != null)
		{
			UISprite oldIcon = iconTransform.GetComponent<UISprite>();
			if (oldIcon != null) oldIcon.enabled = false;
			if (iconTexture != null)
			{
				UITexture texture = iconTransform.gameObject.AddComponent<UITexture>();
				texture.mainTexture = iconTexture;
				texture.uvRect = new Rect((option.icon % 3) / 3f, 1f - ((option.icon / 3) + 1) / 3f, 1f / 3f, 1f / 3f);
				texture.depth = oldIcon != null ? oldIcon.depth + 1 : 9;
				texture.pivot = UIWidget.Pivot.Center;
			}
		}

		UISprite[] sprites = button.GetComponentsInChildren<UISprite>(true);
		UIAtlas atlas = null;
		for (int i = 0; i < sprites.Length; i++) if (sprites[i].atlas != null) { atlas = sprites[i].atlas; break; }
		UIPopupList popup = button.AddComponent<UIPopupList>();
		popup.atlas = atlas;
		popup.font = label.font;
		popup.textLabel = null;
		popup.backgroundSprite = "whitebox";
		popup.highlightSprite = "button_fill_selected";
		popup.backgroundColor = new Color(0.08f, 0.19f, 0.36f, 0.98f);
		popup.highlightColor = new Color(0.2f, 0.65f, 0.95f, 1f);
		popup.textColor = Color.white;
		popup.padding = new Vector2(10f, 8f);
		popup.textScale = 0.8f;
		popup.position = UIPopupList.Position.Auto;
		popup.items.Clear();
		for (int i = 0; i < option.values.Length; i++) popup.items.Add(option.id == "graphics" || option.id == "speed" ? CustomGameSettings.Translate(option.values[i]) : option.values[i]);
		popup.selection = option.id == "graphics" || option.id == "speed" ? CustomGameSettings.Translate(option.selected) : option.selected;

		SettingsAdvancedOption receiver = button.AddComponent<SettingsAdvancedOption>();
		receiver.Initialize(option.id, option.title, label);
		popup.eventReceiver = button;
		popup.functionName = "OnOptionChosen";
		label.text = receiver.BuildLabel(option.selected);
	}

	public void RefreshAllOptions()
	{
		SettingsAdvancedOption[] options = GetComponentsInChildren<SettingsAdvancedOption>(true);
		for (int i = 0; i < options.Length; i++) options[i].RefreshCurrent();
		Transform titleTransform = transform.Find("3Title");
		if (titleTransform != null)
		{
			UILabel titleLabel = titleTransform.GetComponent<UILabel>();
			if (titleLabel != null) titleLabel.text = "Settings";
		}
		Localization.instance.ApplyToAllLabels();
	}
}
