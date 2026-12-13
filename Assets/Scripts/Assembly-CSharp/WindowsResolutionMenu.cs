#if !UNITY_EDITOR && (UNITY_STANDALONE_WIN || UNITY_WSA)
using UnityEngine;

/// <summary>
/// Shows a resolution chooser before the first game scene in Windows builds.
/// The native option uses borderless fullscreen; the two portrait options use
/// windowed mode at the exact requested dimensions.
/// </summary>
public sealed class WindowsResolutionMenu : MonoBehaviour
{
    private const int PortraitWidth720 = 720;
    private const int PortraitHeight1280 = 1280;
    private const int PortraitWidth608 = 608;
    private const int PortraitHeight1080 = 1080;

    private bool _selectionMade;
    private float _previousTimeScale = 1f;
    private bool _previousAudioPause;
    private int _styleScreenHeight = -1;
    private GUIStyle _panelStyle;
    private GUIStyle _titleStyle;
    private GUIStyle _descriptionStyle;
    private GUIStyle _buttonStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateBeforeFirstScene()
    {
        if (FindObjectOfType<WindowsResolutionMenu>() != null)
        {
            return;
        }

        GameObject menuObject = new GameObject("WindowsResolutionMenu");
        DontDestroyOnLoad(menuObject);
        menuObject.AddComponent<WindowsResolutionMenu>();
    }

    private void Awake()
    {
        _previousTimeScale = Time.timeScale;
        _previousAudioPause = AudioListener.pause;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    private void Update()
    {
        if (_selectionMade)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            ApplyFullscreenResolution();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            ApplyWindowedResolution(PortraitWidth720, PortraitHeight1280);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
        {
            ApplyWindowedResolution(PortraitWidth608, PortraitHeight1080);
        }
    }

    private void OnGUI()
    {
        if (_selectionMade)
        {
            return;
        }

        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1100f, Screen.height / 700f), 0.7f, 1.25f);
        EnsureStyles(scale);

        Color previousColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previousColor;

        float panelWidth = Mathf.Min(660f * scale, Screen.width - 28f);
        float panelHeight = Mathf.Min(410f * scale, Screen.height - 24f);
        Rect panel = new Rect((Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f, panelWidth, panelHeight);
        GUI.Box(panel, GUIContent.none, _panelStyle);

        float sidePadding = 28f * scale;
        float contentWidth = panelWidth - sidePadding * 2f;
        float titleHeight = 48f * scale;
        GUI.Label(new Rect(panel.x + sidePadding, panel.y + 22f * scale,
            contentWidth, titleHeight), "Escolha a resolução", _titleStyle);
        GUI.Label(new Rect(panel.x + sidePadding, panel.y + 72f * scale,
            contentWidth, 46f * scale),
            "A seleção será aplicada antes de abrir o jogo.", _descriptionStyle);

        float buttonHeight = 62f * scale;
        float buttonGap = 12f * scale;
        float buttonsTop = panel.y + 132f * scale;
        float buttonX = panel.x + sidePadding;
        Rect buttonRect = new Rect(buttonX, buttonsTop, contentWidth, buttonHeight);

        if (GUI.Button(buttonRect, "Padrão (tela preenchida)", _buttonStyle))
        {
            ApplyFullscreenResolution();
        }

        buttonRect.y += buttonHeight + buttonGap;
        if (GUI.Button(buttonRect, "720 x 1280 (janela)", _buttonStyle))
        {
            ApplyWindowedResolution(PortraitWidth720, PortraitHeight1280);
        }

        buttonRect.y += buttonHeight + buttonGap;
        if (GUI.Button(buttonRect, "608 x 1080 (janela)", _buttonStyle))
        {
            ApplyWindowedResolution(PortraitWidth608, PortraitHeight1080);
        }

        GUI.Label(new Rect(panel.x + sidePadding, panel.y + panelHeight - 34f * scale,
            contentWidth, 22f * scale), "Você também pode escolher com as teclas 1, 2 ou 3.",
            _descriptionStyle);
    }

    private void EnsureStyles(float scale)
    {
        if (_styleScreenHeight == Screen.height && _buttonStyle != null)
        {
            return;
        }

        _styleScreenHeight = Screen.height;
        _panelStyle = new GUIStyle(GUI.skin.box);
        _panelStyle.alignment = TextAnchor.MiddleCenter;
        _panelStyle.padding = new RectOffset(16, 16, 16, 16);

        _titleStyle = new GUIStyle(GUI.skin.label);
        _titleStyle.alignment = TextAnchor.MiddleCenter;
        _titleStyle.fontSize = Mathf.RoundToInt(30f * scale);
        _titleStyle.fontStyle = FontStyle.Bold;
        _titleStyle.normal.textColor = Color.white;

        _descriptionStyle = new GUIStyle(GUI.skin.label);
        _descriptionStyle.alignment = TextAnchor.MiddleCenter;
        _descriptionStyle.fontSize = Mathf.RoundToInt(15f * scale);
        _descriptionStyle.wordWrap = true;
        _descriptionStyle.normal.textColor = new Color(0.86f, 0.86f, 0.86f, 1f);

        _buttonStyle = new GUIStyle(GUI.skin.button);
        _buttonStyle.alignment = TextAnchor.MiddleCenter;
        _buttonStyle.fontSize = Mathf.RoundToInt(21f * scale);
        _buttonStyle.fontStyle = FontStyle.Bold;
        _buttonStyle.wordWrap = true;
        _buttonStyle.normal.textColor = Color.white;
    }

    private void ApplyFullscreenResolution()
    {
        Resolution monitorResolution = Screen.currentResolution;
        int width = monitorResolution.width > 0 ? monitorResolution.width : Screen.width;
        int height = monitorResolution.height > 0 ? monitorResolution.height : Screen.height;
        Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
        FinishSelection();
    }

    private void ApplyWindowedResolution(int width, int height)
    {
        Screen.SetResolution(width, height, FullScreenMode.Windowed);
        FinishSelection();
    }

    private void FinishSelection()
    {
        _selectionMade = true;
        Time.timeScale = _previousTimeScale;
        AudioListener.pause = _previousAudioPause;
        Destroy(gameObject);
    }
}
#endif
