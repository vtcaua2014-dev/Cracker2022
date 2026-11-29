using UnityEngine;

public class FrameRateSettings : MonoBehaviour
{
	private const string PreferenceKey = "GAME_TARGET_FRAME_RATE";
	private const int DefaultFrameRate = 60;

	private UILabel titleLabel;
	private UILabel descriptionLabel;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void ApplySavedFrameRate()
	{
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = GetSavedFrameRate();
	}

	private static int GetSavedFrameRate()
	{
		int saved = PlayerPrefs.GetInt(PreferenceKey, DefaultFrameRate);
		return saved == 30 || saved == 60 || saved == 120 ? saved : DefaultFrameRate;
	}

	private static void SetFrameRate(int frameRate)
	{
		if (frameRate != 30 && frameRate != 60 && frameRate != 120)
		{
			frameRate = DefaultFrameRate;
		}

		PlayerPrefs.SetInt(PreferenceKey, frameRate);
		PlayerPrefs.Save();
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = frameRate;
	}

	private void Awake()
	{
		UILabel[] labels = GetComponentsInChildren<UILabel>(true);
		foreach (UILabel label in labels)
		{
			string childName = label.gameObject.name.ToLowerInvariant();
			if (childName.Contains("title"))
			{
				titleLabel = label;
			}
			else if (childName.Contains("desc"))
			{
				descriptionLabel = label;
			}
		}

		UISprite[] sprites = GetComponentsInChildren<UISprite>(true);
		foreach (UISprite sprite in sprites)
		{
			string childName = sprite.gameObject.name.ToLowerInvariant();
			if (childName.Contains("icon") || childName.Contains("slash") || childName.Contains("hallow"))
			{
				sprite.gameObject.SetActive(false);
			}
		}
		RefreshLabels();
	}

	public void Cycle(GameObject clickedButton)
	{
		int current = GetSavedFrameRate();
		int next = current == 30 ? 60 : current == 60 ? 120 : 30;
		SetFrameRate(next);
		RefreshLabels();
	}

	private void RefreshLabels()
	{
		int frameRate = GetSavedFrameRate();
		if (titleLabel != null)
		{
			titleLabel.text = "FPS: " + frameRate;
		}
		if (descriptionLabel != null)
		{
			descriptionLabel.text = "Tap to cycle 30 / 60 / 120 FPS";
		}
	}
}
