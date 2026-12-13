using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

/// <summary>
/// Lightweight online race lobby. It is visible from the existing FrontUI menu
/// and during an online run; the game's single-player path is left untouched.
/// </summary>
public sealed class FusionRaceLobby : MonoBehaviour
{
    private const string PlayerPrefabResourcePath = "FusionMultiplayer/FusionRacePlayer";
    private const int MaxPlayers = 4;

    private NetworkRunner _runner;
    private FusionRacePlayerState _localPlayer;
    private string _roomCode = string.Empty;
    private string _status = string.Empty;
    private bool _showLobby;
    private bool _isConnecting;
    private bool _localRaceStarted;
    private bool _isSpectatingRace;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateLobbyIfNeeded()
    {
        if (UnityEngine.Object.FindObjectOfType<FusionRaceLobby>() != null)
        {
            return;
        }

        GameObject lobbyObject = new GameObject("Fusion Online Race Lobby");
        lobbyObject.AddComponent<FusionRaceLobby>();
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        _roomCode = UnityEngine.Random.Range(100000, 999999).ToString();
    }

    private void Update()
    {
        if (_runner == null || !_runner.IsRunning)
        {
            return;
        }

        if (_localPlayer == null)
        {
            _localPlayer = FindLocalPlayerState();
        }

        Game game = Game.Instance;
        if (_localPlayer != null && _localPlayer.Object != null && _localRaceStarted && !_isSpectatingRace)
        {
            bool isRunning = game != null && game.isInGame != null && game.isInGame.Value && !game.isDead;
            int meters = Mathf.RoundToInt(GameStats.Instance.meters);
            _localPlayer.UpdateLocalRun(meters, isRunning);
        }

        FusionRacePlayerState captain = FindCaptain();
        if (captain == null || !captain.RaceStarted || _localRaceStarted)
        {
            return;
        }

        // A player who joins after the shared start has already happened waits
        // for a new room rather than starting an unrelated local run.
        if (_localPlayer == null || !_localPlayer.IsReady)
        {
            _localRaceStarted = true;
            _isSpectatingRace = true;
            _status = "A corrida já começou; você entrou como espectador.";
            return;
        }

        if (!IsOnFrontMenu() || game == null)
        {
            return;
        }

        _localPlayer.SetReady(false);
        UIScreenController screenController = UIScreenController.Instance;
        if (screenController != null)
        {
            screenController.PushScreen(null, "IngameUI");
        }

        game.StartNewRun();
        _localRaceStarted = true;
        _status = "Corrida iniciada! Boa sorte.";
    }

    private bool IsOnFrontMenu()
    {
        return UIScreenController.isInstanced &&
               UIScreenController.Instance.GetTopScreenName() == "FrontUI";
    }

    private async void ConnectToRoom()
    {
        if (_isConnecting || (_runner != null && _runner.IsRunning))
        {
            return;
        }

        _roomCode = NormalizeRoomCode(_roomCode);
        if (_roomCode.Length < 4)
        {
            _status = "Use um código de sala com pelo menos 4 caracteres.";
            return;
        }

        GameObject playerPrefab = Resources.Load<GameObject>(PlayerPrefabResourcePath);
        if (playerPrefab == null || playerPrefab.GetComponent<NetworkObject>() == null)
        {
            _status = "Prefab Fusion ausente. Abra o projeto no Unity e aguarde a configuração do multiplayer.";
            Debug.LogError(_status);
            return;
        }

        _isConnecting = true;
        _status = "Conectando ao Photon Cloud...";
        GameObject runnerObject = new GameObject("Photon Fusion NetworkRunner");
        DontDestroyOnLoad(runnerObject);
        NetworkRunner runner = runnerObject.AddComponent<NetworkRunner>();
        _runner = runner;

        try
        {
            StartGameResult result = await runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = _roomCode,
                PlayerCount = MaxPlayers
            });

            if (!result.Ok)
            {
                string detail = string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? result.ShutdownReason.ToString()
                    : result.ErrorMessage;
                _status = "Não foi possível entrar/criar a sala: " + detail;
                _runner = null;
                if (runner != null)
                {
                    await runner.Shutdown();
                }
                return;
            }

            NetworkObject playerObject = runner.Spawn(
                playerPrefab.GetComponent<NetworkObject>(),
                Vector3.zero,
                Quaternion.identity,
                runner.LocalPlayer);

            _localPlayer = playerObject != null ? playerObject.GetComponent<FusionRacePlayerState>() : null;
            if (_localPlayer == null)
            {
                _status = "A sala conectou, mas o estado do corredor não foi criado.";
                _runner = null;
                await runner.Shutdown();
                return;
            }

            _localRaceStarted = false;
            _isSpectatingRace = false;
            _status = "Conectado. Compartilhe o código da sala com os outros jogadores.";
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            _status = "Falha de conexão: " + exception.Message;
            _runner = null;
            if (runner != null)
            {
                try
                {
                    await runner.Shutdown();
                }
                catch (Exception shutdownException)
                {
                    Debug.LogWarning("Falha ao encerrar o NetworkRunner: " + shutdownException.Message);
                }
            }
        }
        finally
        {
            _isConnecting = false;
        }
    }

    private async void LeaveRoom()
    {
        if (_isConnecting)
        {
            return;
        }

        NetworkRunner runner = _runner;
        _runner = null;
        _localPlayer = null;
        _localRaceStarted = false;
        _isSpectatingRace = false;
        _status = "Você saiu da sala.";

        if (runner != null)
        {
            try
            {
                await runner.Shutdown();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Falha ao encerrar o NetworkRunner: " + exception.Message);
            }
        }
    }

    private FusionRacePlayerState FindLocalPlayerState()
    {
        FusionRacePlayerState[] states = FindObjectsOfType<FusionRacePlayerState>();
        foreach (FusionRacePlayerState state in states)
        {
            if (state != null && state.Object != null && state.Object.HasStateAuthority)
            {
                return state;
            }
        }

        return null;
    }

    private FusionRacePlayerState FindCaptain()
    {
        FusionRacePlayerState[] states = FindObjectsOfType<FusionRacePlayerState>();
        foreach (FusionRacePlayerState state in states)
        {
            if (state != null && state.Object != null && state.IsCaptain)
            {
                return state;
            }
        }

        return null;
    }

    private List<FusionRacePlayerState> GetPlayerStates()
    {
        FusionRacePlayerState[] found = FindObjectsOfType<FusionRacePlayerState>();
        List<FusionRacePlayerState> players = new List<FusionRacePlayerState>(found.Length);
        foreach (FusionRacePlayerState state in found)
        {
            if (state != null && state.Object != null)
            {
                players.Add(state);
            }
        }

        players.Sort((left, right) => right.DistanceMeters.CompareTo(left.DistanceMeters));
        return players;
    }

    private int GetConnectedPlayerCount()
    {
        if (_runner == null || !_runner.IsRunning)
        {
            return 0;
        }

        int count = 0;
        foreach (PlayerRef player in _runner.ActivePlayers)
        {
            count++;
        }

        return count;
    }

    private bool AreAllPlayersReady(List<FusionRacePlayerState> players)
    {
        int connectedCount = GetConnectedPlayerCount();
        if (connectedCount < 2 || players.Count < connectedCount)
        {
            return false;
        }

        foreach (FusionRacePlayerState player in players)
        {
            if (!player.IsReady)
            {
                return false;
            }
        }

        return true;
    }

    private void OnGUI()
    {
        bool onFrontMenu = IsOnFrontMenu();
        if (_runner == null && !onFrontMenu)
        {
            return;
        }

        float width = Mathf.Max(220f, Mathf.Min(330f, Screen.width - 20f));
        float x = Mathf.Max(10f, Screen.width - width - 10f);

        if (_runner == null)
        {
            Rect launchButton = new Rect(x, 12f, width, 42f);
            if (!_showLobby && GUI.Button(launchButton, "CORRIDA ONLINE"))
            {
                _showLobby = true;
            }

            if (!_showLobby)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(x, 60f, width, 230f), GUI.skin.box);
            GUILayout.Label("Corrida online — Photon Fusion 2");
            GUILayout.Label("Digite o mesmo código que seus amigos usarão.");
            _roomCode = GUILayout.TextField(_roomCode, 20);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Novo código"))
            {
                _roomCode = UnityEngine.Random.Range(100000, 999999).ToString();
            }

            GUI.enabled = !_isConnecting;
            if (GUILayout.Button(_isConnecting ? "Conectando..." : "Criar / entrar"))
            {
                ConnectToRoom();
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_status))
            {
                GUILayout.Label(_status, GUILayout.Height(46f));
            }

            if (GUILayout.Button("Fechar"))
            {
                _showLobby = false;
            }
            GUILayout.EndArea();
            return;
        }

        GUILayout.BeginArea(new Rect(x, 12f, width, onFrontMenu ? 350f : 230f), GUI.skin.box);
        GUILayout.Label("CORRIDA ONLINE — SALA " + _roomCode);
        GUILayout.Label("Jogadores: " + GetConnectedPlayerCount() + "/" + MaxPlayers);

        List<FusionRacePlayerState> players = GetPlayerStates();
        foreach (FusionRacePlayerState player in players)
        {
            string name = player.DisplayName.ToString();
            if (string.IsNullOrEmpty(name))
            {
                name = "Corredor";
            }

            string state = player.IsRunning ? "correndo" : "aguardando";
            GUILayout.Label(name + " — " + player.DistanceMeters + " m — " + state);
        }

        FusionRacePlayerState captain = FindCaptain();
        bool raceStarted = captain != null && captain.RaceStarted;
        bool countdownActive = captain != null && captain.StartCountdown.IsRunning;

        if (raceStarted)
        {
            GUILayout.Label(_isSpectatingRace
                ? "A corrida já começou; você entrou como espectador."
                : "Corrida em andamento. A distância é atualizada ao vivo.");
        }
        else if (countdownActive)
        {
            GUILayout.Label("Largada sincronizada em 3 segundos...");
        }
        else if (onFrontMenu && _localPlayer != null)
        {
            bool localReady = _localPlayer.IsReady;
            if (GUILayout.Button(localReady ? "Cancelar prontidão" : "Estou pronto"))
            {
                _localPlayer.SetReady(!localReady);
            }

            GUILayout.Label("Prontos: " + CountReadyPlayers(players) + "/" + GetConnectedPlayerCount());
            if (_localPlayer.IsCaptain)
            {
                GUI.enabled = AreAllPlayersReady(players);
                if (GUILayout.Button("Iniciar corrida"))
                {
                    _localPlayer.RPC_RequestStartRace();
                }
                GUI.enabled = true;
            }
            else
            {
                GUILayout.Label("O anfitrião inicia quando todos estiverem prontos.");
            }
        }

        if (!string.IsNullOrEmpty(_status))
        {
            GUILayout.Label(_status);
        }

        GUI.enabled = !_isConnecting;
        if (GUILayout.Button("Sair da sala"))
        {
            LeaveRoom();
        }
        GUI.enabled = true;
        GUILayout.EndArea();
    }

    private int CountReadyPlayers(List<FusionRacePlayerState> players)
    {
        int ready = 0;
        foreach (FusionRacePlayerState player in players)
        {
            if (player.IsReady)
            {
                ready++;
            }
        }

        return ready;
    }

    private static string NormalizeRoomCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        char[] filtered = value.Trim().ToUpperInvariant().ToCharArray();
        System.Text.StringBuilder result = new System.Text.StringBuilder(filtered.Length);
        foreach (char character in filtered)
        {
            if (char.IsLetterOrDigit(character) || character == '-' || character == '_')
            {
                result.Append(character);
            }
        }

        return result.ToString();
    }
}
