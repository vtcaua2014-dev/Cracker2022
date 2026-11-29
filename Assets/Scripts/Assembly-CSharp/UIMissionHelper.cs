using UnityEngine;

public class UIMissionHelper : MonoBehaviour
{
	[SerializeField]
	private UILabel missionsLabel;

	[SerializeField]
	private UICheckbox MissionCheckBox1;

	[SerializeField]
	private UICheckbox MissionCheckBox2;

	[SerializeField]
	private UICheckbox MissionCheckBox3;

	[SerializeField]
	private UILabel MissionLabel1;

	[SerializeField]
	private UILabel MissionLabel2;

	[SerializeField]
	private UILabel MissionLabel3;

	[SerializeField]
	private UILabel MissionNumber1;

	[SerializeField]
	private UILabel MissionNumber2;

	[SerializeField]
	private UILabel MissionNumber3;

	[SerializeField]
	private UISlider missionProgressSlider;

	[SerializeField]
	private UILabel progressLabel;

	[SerializeField]
	private UILabel missionGoalLabel;

	[SerializeField]
	private UILabel missionGoalLabelLine2;

	[SerializeField]
	private UISprite MissionGoalSprite;

	[SerializeField]
	private UILabel MissionSetLabel;

	[SerializeField]
	private UILabel RewardExplanationLine1;

	[SerializeField]
	private UILabel RewardExplanationLine2;

	private bool isMissionScreen;

	private MissionInfo[] _cachedMissionInfo = new MissionInfo[3];

	private int _cachedMissionSet;

	private bool hasCached;
	private string cachedLanguage;

	private MissionInfo[] _currentMissions;

	private int oneOfEach
	{
		get
		{
			int num = 4;
			if (GameStats.Instance.doubleMultiplierPickups != 0)
			{
				num--;
			}
			if (GameStats.Instance.coinMagnetsPickups != 0)
			{
				num--;
			}
			if (GameStats.Instance.superSneakerPickups != 0)
			{
				num--;
			}
			if (GameStats.Instance.jetpackPickups != 0)
			{
				num--;
			}
			return num;
		}
	}

	private void OnEnable()
	{
		InitSettings();
		PlayerInfo.Instance.CheckIfWeShouldRemoveProgressForDailyQuestInRow();
		Update();
		if (UIScreenController.Instance.GetCurrentPopupName() == "Mission_popup")
		{
			GetComponent<UIPanel>().widgetsAreStatic = false;
		}
	}

	private void InitSettings()
	{
		isMissionScreen = !(MissionSetLabel == null);
	}

	private void Update()
	{
		string language = Localization.instance.currentLanguage;
		if (cachedLanguage != language) { cachedLanguage = language; hasCached = false; }
		_currentMissions = Missions.Instance.GetMissionInfo();
		if (hasCached)
		{
			bool flag = true;
			for (int i = 0; i < 3; i++)
			{
				if (_cachedMissionInfo[i].progress != _currentMissions[i].progress || _cachedMissionInfo[i].complete != _currentMissions[i].complete)
				{
					flag = false;
				}
			}
			if (_cachedMissionSet != Missions.Instance.currentMissionSet)
			{
				flag = false;
			}
			if (flag)
			{
				return;
			}
		}
		MissionLabel2.text = string.Format(Localization.instance.Get(_currentMissions[1].template.description), _currentMissions[1].mission.goal, _currentMissions[1].mission.goal - _currentMissions[1].progress);
		MissionLabel3.text = string.Format(Localization.instance.Get(_currentMissions[2].template.description), _currentMissions[2].mission.goal, _currentMissions[2].mission.goal - _currentMissions[2].progress);
		MissionCheckBox1.isChecked = _currentMissions[0].complete;
		MissionCheckBox2.isChecked = _currentMissions[1].complete;
		MissionCheckBox3.isChecked = _currentMissions[2].complete;
		hasCached = true;
		LabelAndNumberUpdate(0, MissionLabel1, MissionNumber1);
		LabelAndNumberUpdate(1, MissionLabel2, MissionNumber2);
		LabelAndNumberUpdate(2, MissionLabel3, MissionNumber3);
		MissionLabel1.alpha = ((!_currentMissions[0].complete) ? 1f : 0.5f);
		MissionLabel2.alpha = ((!_currentMissions[1].complete) ? 1f : 0.5f);
		MissionLabel3.alpha = ((!_currentMissions[2].complete) ? 1f : 0.5f);
		_cachedMissionInfo[0] = _currentMissions[0];
		_cachedMissionInfo[1] = _currentMissions[1];
		_cachedMissionInfo[2] = _currentMissions[2];
		_cachedMissionSet = Missions.Instance.currentMissionSet;
		int num = 0;
		for (int j = 0; j < 3; j++)
		{
			if (_currentMissions[j].complete)
			{
				num++;
			}
		}
		missionProgressSlider.sliderValue = (float)num / 3f;
		progressLabel.text = string.Format(Localization.instance.Get("{0:0 %}   DONE"), (float)num / 3f);
		if (isMissionScreen)
		{
			MissionSetLabel.text = string.Format(Localization.instance.Get("MISSION SET Number {0}"), PlayerInfo.Instance.missionCompletedSum);
			if (PlayerInfo.Instance.rawMultiplier == 30)
			{
				RewardExplanationLine1.text = "Super";
				RewardExplanationLine2.text = "Mystery Box";
			}
			else
			{
				RewardExplanationLine1.text = "Score";
				RewardExplanationLine2.text = "Multiplier";
			}
		}
		if (PlayerInfo.Instance.rawMultiplier == 30)
		{
			missionGoalLabel.text = string.Empty;
			if (isMissionScreen)
			{
				missionGoalLabelLine2.text = string.Empty;
			}
			MissionGoalSprite.enabled = true;
		}
		else
		{
			if (isMissionScreen)
			{
				missionGoalLabel.text = "x" + (PlayerInfo.Instance.rawMultiplier + 1);
				missionGoalLabelLine2.text = "Score";
			}
			else
			{
				missionGoalLabel.text = "x" + (PlayerInfo.Instance.rawMultiplier + 1);
			}
			MissionGoalSprite.enabled = false;
		}
	}

	private void LabelAndNumberUpdate(int missionArrayNr, UILabel sendMissionLabel, UILabel sendMissionNumber)
	{
		if (_currentMissions[missionArrayNr].complete)
		{
			string format = ((_currentMissions[missionArrayNr].mission.goal != 1) ? _currentMissions[missionArrayNr].template.ultraShortDescription : _currentMissions[missionArrayNr].template.ultraShortDescriptionSingle);
			sendMissionLabel.text = string.Format(Localization.instance.Get(format), _currentMissions[missionArrayNr].mission.goal);
			sendMissionNumber.text = string.Empty;
			return;
		}
		string format2 = ((_currentMissions[missionArrayNr].mission.goal != 1) ? _currentMissions[missionArrayNr].template.description : _currentMissions[missionArrayNr].template.descriptionSingle);
		if (_currentMissions[missionArrayNr].mission.type == Missions.MissionType.TimeDeath)
		{
			if (UIScreenController.Instance.GetTopScreenName() == "PauseUI")
			{
				sendMissionLabel.text = string.Format(Localization.instance.Get(format2), _currentMissions[missionArrayNr].mission.goal, (int)Game.Instance.GetDuration());
				hasCached = false;
			}
			else
			{
				sendMissionLabel.text = string.Format(Localization.instance.Get(format2), _currentMissions[missionArrayNr].mission.goal, 0);
			}
		}
		else if (_currentMissions[missionArrayNr].mission.type == Missions.MissionType.OneOfEachPowerup)
		{
			sendMissionLabel.text = string.Format(Localization.instance.Get(format2), _currentMissions[missionArrayNr].mission.goal, oneOfEach);
		}
		else
		{
			sendMissionLabel.text = string.Format(Localization.instance.Get(format2), _currentMissions[missionArrayNr].mission.goal, _currentMissions[missionArrayNr].mission.goal - _currentMissions[missionArrayNr].progress);
		}
		sendMissionNumber.text = missionArrayNr + 1 + string.Empty;
	}
}
