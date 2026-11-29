using System;
using UnityEngine;

public class UICharacterBuyButton : MonoBehaviour
{
	[SerializeField]
	private UILabel priceLabel;

	[SerializeField]
	private UILabel expirePriceLabel;

	[SerializeField]
	private UILabel expireTimeLabel;

	private BoxCollider col;

	private bool isEnabled = true;

	private bool _purchaseInProgress;

	public Action OnChangedCurrentlyShown;

	private bool _hasInited;

	private Characters.CharacterType _currentCharacter;

	private void OnEnable()
	{
		if (_hasInited)
		{
			isEnabled = true;
			UIModelController.Instance.AddOnChangedCurrentlyShownHandler(OnChangedCurrentlyShownModel);
			OnChangedCurrentlyShownModel();
		}
	}

	private void OnDisable()
	{
		UIModelController.Instance.RemoveOnChangedCurrentlyShownHandler(OnChangedCurrentlyShownModel);
	}

	private void Start()
	{
		if (!_hasInited)
		{
			col = GetComponent<BoxCollider>();
			isEnabled = true;
			UIModelController.Instance.AddOnChangedCurrentlyShownHandler(OnChangedCurrentlyShownModel);
			OnChangedCurrentlyShownModel();
			_hasInited = true;
		}
	}

	private void OnClick()
	{
		if (!_purchaseInProgress)
		{
			int currentlyShownModel = UIModelController.Instance.currentlyShownModel;
			Characters.CharacterType characterType = (Characters.CharacterType)currentlyShownModel;
			PurchaseHandler.Instance.PurchaseCharacter(characterType, this);
		}
	}

	private void Update()
	{
		if (expireTimeLabel.enabled)
		{
			TimeSpan timeSpan = ThemeManager.Instance.themeForSeason(Characters.characterData[_currentCharacter].characterSeason).TimeToExpire;
			if (timeSpan < TimeSpan.Zero)
			{
				timeSpan = TimeSpan.Zero;
			}
			expireTimeLabel.text = string.Format(Localization.instance.Get(timeSpan.Days == 1 ? "{0} day {1:00}:{2:00}:{3:00}" : "{0} days {1:00}:{2:00}:{3:00}"), timeSpan.Days, timeSpan.Hours, timeSpan.Minutes, timeSpan.Seconds);
		}
	}

	private void OnChangedCurrentlyShownModel()
	{
		Characters.CharacterType currentlyShownModel = (Characters.CharacterType)UIModelController.Instance.currentlyShownModel;
		Characters.Model model = Characters.characterData[currentlyShownModel];
		if (model.unlockType != Characters.UnlockType.coins)
		{
			hideAndDisable();
			return;
		}
		if (PlayerInfo.Instance.IsCollectionComplete(currentlyShownModel) ? true : false)
		{
			hideAndDisable();
			return;
		}
		int price = model.Price;
		priceLabel.text = price.ToString();
		expirePriceLabel.text = price.ToString();
		if (model.characterSeason != PlayerInfo.Season.none)
		{
			_currentCharacter = currentlyShownModel;
			TimeSpan timeSpan = ThemeManager.Instance.themeForSeason(model.characterSeason).TimeToExpire;
			if (timeSpan < TimeSpan.Zero)
			{
				timeSpan = TimeSpan.Zero;
			}
			expireTimeLabel.text = string.Format(Localization.instance.Get(timeSpan.Days == 1 ? "{0} day {1:00}:{2:00}:{3:00}" : "{0} days {1:00}:{2:00}:{3:00}"), timeSpan.Days, timeSpan.Hours, timeSpan.Minutes, timeSpan.Seconds);
			expireTimeLabel.gameObject.active = true;
			expirePriceLabel.gameObject.active = true;
			expirePriceLabel.enabled = true;
			expireTimeLabel.enabled = true;
			expirePriceLabel.SendMessage("CreatePanel", SendMessageOptions.DontRequireReceiver);
			expireTimeLabel.SendMessage("CreatePanel", SendMessageOptions.DontRequireReceiver);
			priceLabel.enabled = false;
		}
		else
		{
			priceLabel.enabled = true;
			expirePriceLabel.enabled = false;
			expireTimeLabel.enabled = false;
			priceLabel.SendMessage("CreatePanel", SendMessageOptions.DontRequireReceiver);
		}
		showAndEnable();
	}

	private void hideAndDisable()
	{
		for (int i = 0; i < base.transform.childCount; i++)
		{
			Transform child = base.transform.GetChild(i);
			child.gameObject.active = false;
		}
		col.enabled = false;
		isEnabled = false;
		expireTimeLabel.gameObject.active = false;
		expirePriceLabel.gameObject.active = false;
	}

	private void showAndEnable()
	{
		if (!isEnabled)
		{
			for (int i = 0; i < base.transform.childCount; i++)
			{
				Transform child = base.transform.GetChild(i);
				child.gameObject.active = true;
			}
			if (priceLabel.enabled)
			{
				priceLabel.panel.Refresh();
			}
			else
			{
				expirePriceLabel.panel.Refresh();
			}
			col.enabled = true;
			isEnabled = true;
		}
	}

	public void PurchaseSuccessful()
	{
		_purchaseInProgress = false;
		UIModelController.Instance.SelectCurrentModel();
	}

	public void PurchaseFailure()
	{
		_purchaseInProgress = false;
	}
}
