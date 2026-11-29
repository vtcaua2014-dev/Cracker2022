using System;
using System.Collections.Generic;
using UnityEngine;

public class CharacterScreen : MonoBehaviour
{
	private const float DEFAULT_SCALE_FACTOR = 7f;

	private const float FOCUSED_SCALE_FACTOR = 10f;

	[SerializeField]
	private GameObject characterScrollAnchor;

	[SerializeField]
	private UIGrid characterGrid;

	[SerializeField]
	private GameObject overlayParent;

	[SerializeField]
	private UIPanel scrollPanel;

	[SerializeField]
	private GameObject char2dElements;

	[SerializeField]
	private GameObject dummyObject;

	[SerializeField]
	private UILabel nameLabel;

	[SerializeField]
	private UILabel themeLimitedLabel;

	[SerializeField]
	private UISprite backgroundSticker;

	[SerializeField]
	private UILabel stickerDayLabel;

	[SerializeField]
	private UILabel stickerLeftLabel;

	private bool _hasInited;

	private CenterOnChild _centerer;

	private float _cellWidth;

	private bool _hasShownModel;
	private string _lastLanguage;

	private Characters.CharacterType _cachedModelType;

	private List<GameObject> characters = new List<GameObject>();

	private List<CharacterOverlayHelper> characterHelpers = new List<CharacterOverlayHelper>();

	private List<CharacterOverlayIndex> characterIndices = new List<CharacterOverlayIndex>();

	[SerializeField]
	private AudioClip selectSound;

	private bool _inappOverlayActive;

	private bool _popupActive;

	private bool _charactersEnabled;

	private void Start()
	{
		if (!_hasInited)
		{
			_cellWidth = characterGrid.cellWidth;
			_centerer = characterGrid.GetComponent<CenterOnChild>();
			InitCharacters();
			_hasInited = true;
		}
		UIModelController.Instance.AddOnChangedCurrentlyShownHandler(_OnChangedCurrentlyShownModel);
		_OnChangedCurrentlyShownModel();
	}

	private void OnEnable()
	{
		if (_hasInited)
		{
			RefreshCharacters();
			UIModelController.Instance.AddOnChangedCurrentlyShownHandler(_OnChangedCurrentlyShownModel);
			_OnChangedCurrentlyShownModel();
			UIModelController.Instance.ShowMenuModel(_cachedModelType);
		}
	}

	private void OnDisable()
	{
		UIModelController.Instance.RemoveOnChangedCurrentlyShownHandler(_OnChangedCurrentlyShownModel);
	}

	private void _OnChangedCurrentlyShownModel()
	{
		Characters.CharacterType currentlyShownModel = (Characters.CharacterType)UIModelController.Instance.currentlyShownModel;
		Characters.Model model = Characters.characterData[currentlyShownModel];
		bool flag = PlayerInfo.Instance.IsCollectionComplete(currentlyShownModel);
		nameLabel.text = model.modelName;
		if (flag)
		{
			if (model.characterSeason != PlayerInfo.Season.none)
			{
				themeLimitedLabel.text = model.characterSeasonLimitedDescription;
				themeLimitedLabel.enabled = true;
			}
			else
			{
				themeLimitedLabel.text = string.Empty;
				themeLimitedLabel.enabled = false;
			}
			stickerDayLabel.text = string.Empty;
			stickerLeftLabel.text = string.Empty;
			stickerDayLabel.enabled = false;
			stickerLeftLabel.enabled = false;
			backgroundSticker.enabled = false;
		}
		else if (model.characterSeason != PlayerInfo.Season.none)
		{
			themeLimitedLabel.enabled = true;
			stickerDayLabel.enabled = true;
			stickerLeftLabel.enabled = true;
			backgroundSticker.enabled = true;
			themeLimitedLabel.text = model.characterSeasonLimitedDescription;
			TimeSpan timeToExpire = ThemeManager.Instance.themeForSeason(model.characterSeason).TimeToExpire;
			if (timeToExpire.Days < 1)
			{
				stickerDayLabel.text = "LAST";
				stickerLeftLabel.text = "DAY";
			}
			else
			{
				stickerDayLabel.text = string.Format(Localization.instance.Get(timeToExpire.Days == 1 ? "{0} DAY" : "{0} DAYS"), timeToExpire.Days);
				stickerLeftLabel.text = "LEFT";
			}
		}
		else
		{
			themeLimitedLabel.text = string.Empty;
			stickerDayLabel.text = string.Empty;
			stickerLeftLabel.text = string.Empty;
			stickerDayLabel.enabled = false;
			themeLimitedLabel.enabled = false;
			stickerLeftLabel.enabled = false;
			backgroundSticker.enabled = false;
		}
	}

	private void InitCharacters()
	{
		PlayerInfo.Season currentSeasonAvailable = PlayerInfo.Instance.currentSeasonAvailable;
		List<KeyValuePair<Characters.CharacterType, Characters.Model>> list = new List<KeyValuePair<Characters.CharacterType, Characters.Model>>();
		foreach (Characters.CharacterType item in Characters.characterOrder)
		{
			Characters.Model value = Characters.characterData[item];
			if (PlayerInfo.Instance.IsCollectionComplete(item) || value.characterSeason == currentSeasonAvailable || value.characterSeason == PlayerInfo.Season.none)
			{
				list.Add(new KeyValuePair<Characters.CharacterType, Characters.Model>(item, value));
			}
		}
		int num = 0;
		foreach (KeyValuePair<Characters.CharacterType, Characters.Model> item2 in list)
		{
			GameObject characterModelPreview = CharacterModelPreviewFactory.Instance.GetCharacterModelPreview(item2.Key.ToString());
			if (characterModelPreview == null)
			{
				Debug.LogWarning("Skipping missing character preview: " + item2.Key);
				continue;
			}
			characterModelPreview.name = string.Format("{0:000}{1}", num, item2.Key.ToString());
			characters.Add(characterModelPreview);
			Transform transform = characterModelPreview.transform;
			transform.parent = characterScrollAnchor.transform;
			transform.localPosition = new Vector3((float)num * _cellWidth, 0f, 50f);
			transform.localScale = Vector3.one * 7f;
			transform.localEulerAngles = new Vector3(53f, 183f, 360f);
			GameObject gameObject = NGUITools.AddChild(overlayParent, char2dElements);
			gameObject.name = string.Format("{0:000}{1}", num, item2.Key.ToString());
			characterHelpers.Add(gameObject.GetComponent<CharacterOverlayHelper>());
			characterHelpers[num].Init(num, item2.Key, transform);
			GameObject gameObject2 = NGUITools.AddChild(characterGrid.gameObject, dummyObject);
			characterIndices.Add(gameObject2.AddComponent<CharacterOverlayIndex>());
			characterIndices[num].index = num;
			gameObject2.name = string.Format("{0:000}{1}", num, item2.Key.ToString());
			num++;
		}
		Utility.SetLayerRecursively(characterScrollAnchor.transform, 29);
		Utility.SetLayerRecursively(overlayParent.transform, 28);
		characterGrid.SendMessage("Start");
		characterGrid.Reposition();
		int num2 = FindVisibleIndex((Characters.CharacterType)PlayerInfo.Instance.currentCharacter);
		_hasShownModel = false;
		if (num2 < 0 && characterIndices.Count > 0) num2 = 0;
		UIModelController.Instance.ActivateCharacterModel();
		if (num2 >= 0)
		{
			_centerer.CenterOnTransform(characterIndices[num2].transform, true);
			_cachedModelType = characterHelpers[num2].GetCharacterType();
			UIModelController.Instance.ShowMenuModel(_cachedModelType);
			_hasShownModel = true;
		}
		float num3 = Mathf.Abs(characterScrollAnchor.transform.localPosition.x);
		for (int i = 0; i < characters.Count; i++)
		{
			float num4 = Mathf.Abs(num3 - (float)i * _cellWidth);
			float num5 = 1.5f * _cellWidth;
			float num6 = Mathf.SmoothStep(10f, 7f, num4 / num5);
			characters[i].transform.localScale = Vector3.one * num6;
		}
	}

	private int FindVisibleIndex(Characters.CharacterType type)
	{
		return characterHelpers.FindIndex(helper => helper.GetCharacterType() == type);
	}

	private void RefreshCharacters()
	{
		PlayerInfo.Season currentSeasonAvailable = PlayerInfo.Instance.currentSeasonAvailable;
		List<KeyValuePair<Characters.CharacterType, Characters.Model>> list = new List<KeyValuePair<Characters.CharacterType, Characters.Model>>();
		foreach (Characters.CharacterType item in Characters.characterOrder)
		{
			Characters.Model value = Characters.characterData[item];
			if (PlayerInfo.Instance.IsCollectionComplete(item) || value.characterSeason == currentSeasonAvailable || value.characterSeason == PlayerInfo.Season.none)
			{
				list.Add(new KeyValuePair<Characters.CharacterType, Characters.Model>(item, value));
			}
		}
		list.RemoveAll(item => !CharacterModelPreviewFactory.Instance.HasPreview(item.Key.ToString()));
		bool flag = list.Count != characterHelpers.Count;
		for (int i = 0; !flag && i < characterHelpers.Count; i++)
		{
			if (list[i].Key != characterHelpers[i].GetCharacterType())
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			return;
		}
		Debug.Log("Refreshing character list");
		foreach (GameObject character in characters)
		{
			character.SetActive(false);
			UnityEngine.Object.Destroy(character);
		}
		characters.Clear();
		foreach (CharacterOverlayHelper characterHelper in characterHelpers)
		{
			characterHelper.gameObject.SetActive(false);
			UnityEngine.Object.Destroy(characterHelper.gameObject);
		}
		characterHelpers.Clear();
		foreach (CharacterOverlayIndex characterIndex in characterIndices)
		{
			characterIndex.gameObject.SetActive(false);
			characterIndex.transform.SetParent(null, false);
			UnityEngine.Object.Destroy(characterIndex.gameObject);
		}
		characterIndices.Clear();
		foreach (Transform item2 in characterGrid.transform)
		{
			item2.gameObject.active = false;
			UnityEngine.Object.Destroy(item2.gameObject);
		}
		overlayParent.transform.localPosition = Vector3.zero;
		characterScrollAnchor.transform.localPosition = new Vector3(0f, characterScrollAnchor.transform.localPosition.y, characterScrollAnchor.transform.localPosition.z);
		scrollPanel.cachedTransform.localPosition = Vector3.zero;
		Vector4 clipRange = scrollPanel.clipRange;
		scrollPanel.clipRange = new Vector4(0f, clipRange.y, clipRange.z, clipRange.w);
		_centerer.ClearCenterObject();
		UnityEngine.Object.Destroy(scrollPanel.GetComponent<SpringPanel>());
		InitCharacters();
	}

	public void ScrollClicked(Vector2 pos)
	{
		bool flag = _centerer.CenterOnClosestChildAtPosition(pos);
		Debug.Log("was focused " + flag);
		if (flag && _centerer.centeredObject != null)
		{
			CharacterOverlayIndex entry = _centerer.centeredObject.GetComponent<CharacterOverlayIndex>();
			if (entry == null || entry.index < 0 || entry.index >= characterHelpers.Count) return;
			Characters.CharacterType type = characterHelpers[entry.index].GetCharacterType();
			UIModelController.Instance.ShowMenuModel(type);
			_cachedModelType = type;
			_hasShownModel = true;
			if (PlayerInfo.Instance.IsCollectionComplete(type))
			{
				UIModelController.Instance.SelectCurrentModel();
				NGUITools.PlaySound(selectSound);
			}
		}
	}

	private void Update()
	{
		if (!_hasInited)
		{
			return;
		}
		string language = Localization.instance.currentLanguage;
		if (_lastLanguage != language)
		{
			_lastLanguage = language;
			_OnChangedCurrentlyShownModel();
		}
		if (_centerer.centeredObject != null)
		{
			CharacterOverlayIndex entry = _centerer.centeredObject.GetComponent<CharacterOverlayIndex>();
			if (entry != null && entry.index >= 0 && entry.index < characterHelpers.Count)
			{
				int index = entry.index;
				Characters.CharacterType characterType = characterHelpers[index].GetCharacterType();
				if (!_hasShownModel || _cachedModelType != characterType)
				{
					_cachedModelType = characterType;
					_hasShownModel = true;
					UIModelController.Instance.ShowMenuModel(characterType);
					characterHelpers[index].SelectedInMenu();
				}
				_centerer.CharacterFocusedFromClick();
			}
		}

		float num2 = -1f * characterScrollAnchor.transform.localPosition.x;
		for (int i = 0; i < characters.Count; i++)
		{
			float num3 = Mathf.Abs(num2 - (float)i * _cellWidth);
			float num4 = 1.5f * _cellWidth;
			float num5 = Mathf.SmoothStep(10f, 7f, num3 / num4);
			characters[i].transform.localScale = Vector3.one * num5;
		}
		if (UIScreenController.Instance.isShowingPopup)
		{
			if (!_popupActive || !_inappOverlayActive)
			{
				_popupActive = true;
			}
		}
		else if (_popupActive && !_inappOverlayActive)
		{
			_popupActive = false;
		}
		if (UIScreenController.Instance.inAppPurchaseOverlay.active)
		{
			if (!_inappOverlayActive)
			{
				_inappOverlayActive = true;
			}
		}
		else if (_inappOverlayActive)
		{
			_inappOverlayActive = false;
		}
		if (_inappOverlayActive || _popupActive)
		{
			if (_charactersEnabled)
			{
				characterScrollAnchor.SetActiveRecursively(false);
				overlayParent.SetActiveRecursively(false);
				_charactersEnabled = false;
			}
		}
		else if (!_charactersEnabled)
		{
			characterScrollAnchor.SetActiveRecursively(true);
			overlayParent.SetActiveRecursively(true);
			_charactersEnabled = true;
		}
	}
}
