using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lobby for Photon Fusion Host/Client sessions with up to three players.
/// Player snapshots are host-published; the legacy physics simulation remains local.
/// </summary>
public sealed class FusionRaceLobby : MonoBehaviour, INetworkRunnerCallbacks
{
    private const string PlayerPrefabResourcePath = "FusionMultiplayer/FusionRacePlayer";
    private const int MaxPlayers = 3;
    private const int DefaultUdpPort = 27015;

    private NetworkRunner _runner;
    private FusionRacePlayerState _localPlayer;
    private string _roomCode = string.Empty;
    private string _radminIp = string.Empty;
    private string _portText = DefaultUdpPort.ToString();
    private string _status = string.Empty;
    private bool _showLobby;
    private bool _isConnecting;
    private bool _localRaceStarted;
    private bool _isSpectatingRace;
    private bool _isHost;
    private bool _requireDirectRadmin;
    private bool _hasOriginalOnlineOverrides;
    private bool _originalTrackTutorial;
    private bool _originalHoverboardAllowed;
    private Character _subscribedCharacter;
    private float _nextSnapshotTime;
    private int _localCollisionCount;
    private int _lastCollisionType;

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
        _roomCode = CreateRoomCode();
    }

    private void OnDestroy()
    {
        UnsubscribeFromCharacter();
        RestoreLocalOnlineOverrides();
        FusionRaceDeterministicRandom.Disable();
    }

    private void RestoreLocalOnlineOverrides()
    {
        if (!_hasOriginalOnlineOverrides)
        {
            return;
        }

        Track track = Track.Instance;
        if (track != null)
        {
            track.tutorial = _originalTrackTutorial;
        }

        Hoverboard hoverboard = Hoverboard.Instance;
        if (hoverboard != null)
        {
            hoverboard.isAllowed = _originalHoverboardAllowed;
        }

        _hasOriginalOnlineOverrides = false;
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

        if (_localPlayer != null)
        {
            CaptureAndSubmitLocalSnapshot();
        }

        FusionRacePlayerState captain = FindCaptain();
        if (captain == null || !captain.RaceStarted || _localRaceStarted)
        {
            return;
        }

        if (_localPlayer == null || !_localPlayer.IsReady)
        {
            _localRaceStarted = true;
            _isSpectatingRace = true;
            _status = "A corrida já começou; você entrou como espectador.";
            return;
        }

        Game game = Game.Instance;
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

        // The host publishes one seed; configure the local scenario before run startup.
        FusionRaceDeterministicRandom.Configure(captain.RaceSeed);
        Track track = Track.Instance;
        Hoverboard hoverboard = Hoverboard.Instance;
        if (!_hasOriginalOnlineOverrides)
        {
            _originalTrackTutorial = track != null && track.tutorial;
            _originalHoverboardAllowed = hoverboard == null || hoverboard.isAllowed;
            _hasOriginalOnlineOverrides = true;
        }
        if (track != null)
        {
            // Avoid peer-specific tutorial progress changing the first generated chunks.
            track.tutorial = false;
            track.IsRunningOnTutorialTrack = false;
        }
        if (hoverboard != null)
        {
            hoverboard.isAllowed = true;
        }
        game.StartNewRun();
        _localRaceStarted = true;
        _status = "Largada sincronizada. Boa corrida!";
    }

    private void CaptureAndSubmitLocalSnapshot()
    {
        if (Time.unscaledTime < _nextSnapshotTime)
        {
            return;
        }
        _nextSnapshotTime = Time.unscaledTime + 0.10f;

        Character character = Character.Instance;
        if (character == null)
        {
            return;
        }
        SubscribeToCharacter(character);

        Game game = Game.Instance;
        bool running = game != null && game.isInGame != null && game.isInGame.Value && !game.isDead;
        bool alive = game == null || !game.isDead;
        int meters = Mathf.RoundToInt(GameStats.Instance.meters);
        int characterIndex = Mathf.Max(0, PlayerInfo.Instance.currentCharacter);
        CharacterModifierCollection modifiers = game != null ? game.Modifiers : null;
        bool hasHoverboard = character.hoverboard != null && character.hoverboard.isActive;
        bool hasJetpack = game != null && game.IsInJetpackMode;
        bool hasSuperSneakers = character.superSneakers != null && character.superSneakers.isActive;
        bool hasCoinMagnet = modifiers != null && modifiers.CoinMagnet != null &&
                             modifiers.IsActive(modifiers.CoinMagnet);
        _localPlayer.SubmitLocalSnapshot(character.transform.position, character.transform.rotation,
            meters, running, alive, characterIndex, _localCollisionCount, _lastCollisionType,
            character.GetMultiplayerAnimationName(), hasHoverboard, hasJetpack,
            hasSuperSneakers, hasCoinMagnet);
    }

    private void SubscribeToCharacter(Character character)
    {
        if (_subscribedCharacter == character)
        {
            return;
        }

        UnsubscribeFromCharacter();
        _subscribedCharacter = character;
        _subscribedCharacter.OnStumble += OnLocalStumble;
        _subscribedCharacter.OnCriticalHit += OnLocalCriticalHit;
    }

    private void UnsubscribeFromCharacter()
    {
        if (_subscribedCharacter != null)
        {
            _subscribedCharacter.OnStumble -= OnLocalStumble;
            _subscribedCharacter.OnCriticalHit -= OnLocalCriticalHit;
            _subscribedCharacter = null;
        }
    }

    private void OnLocalStumble(Character.StumbleType stumbleType)
    {
        _localCollisionCount = Mathf.Min(_localCollisionCount + 1, 10000000);
        _lastCollisionType = 1 + (int)stumbleType;
    }

    private void OnLocalCriticalHit()
    {
        _localCollisionCount = Mathf.Min(_localCollisionCount + 1, 10000000);
        _lastCollisionType = 4;
    }

    private bool IsOnFrontMenu()
    {
        return UIScreenController.isInstanced &&
               UIScreenController.Instance.GetTopScreenName() == "FrontUI";
    }

    /// <summary>
    /// Registers the currently loaded legacy scene stack with Fusion. The first scene is
    /// loaded as Single and additional scenes as Additive, matching LoadScene + Merge.
    /// </summary>
    private static bool TryBuildStartingSceneInfo(out NetworkSceneInfo sceneInfo, out string error)
    {
        sceneInfo = default(NetworkSceneInfo);
        error = string.Empty;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!IsValidBuildScene(activeScene))
        {
            error = "A cena ativa não está nas Build Settings; não foi possível iniciar o gerenciador de cenas Fusion.";
            return false;
        }

        int activeIndex = sceneInfo.AddSceneRef(SceneRef.FromIndex(activeScene.buildIndex),
            LoadSceneMode.Single, LocalPhysicsMode.None, true);
        if (activeIndex < 0)
        {
            error = "O Fusion não conseguiu registrar a cena ativa.";
            return false;
        }

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene loadedScene = SceneManager.GetSceneAt(i);
            if (!IsValidBuildScene(loadedScene) || loadedScene == activeScene)
            {
                continue;
            }

            int addedIndex = sceneInfo.AddSceneRef(SceneRef.FromIndex(loadedScene.buildIndex),
                LoadSceneMode.Additive, LocalPhysicsMode.None, false);
            if (addedIndex < 0)
            {
                error = "O Fusion não conseguiu registrar a cena adicional " + loadedScene.name + ".";
                return false;
            }
        }

        return sceneInfo.SceneCount > 0;
    }

    private static bool IsValidBuildScene(Scene scene)
    {
        return scene.IsValid() && scene.isLoaded && scene.buildIndex >= 0 &&
               scene.buildIndex < SceneManager.sceneCountInBuildSettings;
    }

    private void ConnectAsHost()
    {
        if (!TryValidateHostAddress(out string ipAddress, out ushort port))
        {
            return;
        }
        ConnectToRoom(true, ipAddress, port);
    }

    private void ConnectAsClient()
    {
        ConnectToRoom(false, string.Empty, 0);
    }

    private bool TryValidateHostAddress(out string ipAddress, out ushort port)
    {
        ipAddress = (_radminIp ?? string.Empty).Trim();
        port = 0;
        if (!IPAddress.TryParse(ipAddress, out IPAddress parsedAddress) || parsedAddress.AddressFamily != AddressFamily.InterNetwork)
        {
            _status = "IP inválido: informe um IPv4 virtual válido da Radmin VPN (ex.: 26.x.x.x).";
            return false;
        }

        if (!ushort.TryParse(_portText, out port) || port < 1)
        {
            _status = "Porta UDP inválida: use um número entre 1 e 65535.";
            return false;
        }

        ipAddress = parsedAddress.ToString();
        return true;
    }

    private async void ConnectToRoom(bool createHost, string hostIp, ushort port)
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
            _status = "Prefab Fusion ausente. Abra o projeto no Unity e aguarde o instalador do prefab.";
            Debug.LogError(_status);
            return;
        }

        _isConnecting = true;
        _isHost = createHost;
        _localPlayer = null;
        _localRaceStarted = false;
        _isSpectatingRace = false;
        _localCollisionCount = 0;
        _lastCollisionType = 0;
        _status = createHost ? "Criando sala host no Photon Cloud..." : "Entrando na sala pelo Photon Cloud...";

        // Fusion NetworkRunner instances are single-use: every connection gets a fresh runner.
        GameObject runnerObject = new GameObject("Photon Fusion NetworkRunner");
        DontDestroyOnLoad(runnerObject);
        NetworkRunner runner = runnerObject.AddComponent<NetworkRunner>();
        _runner = runner;
        runner.AddCallbacks(this);

        try
        {
            NetworkSceneInfo startingScenes;
            string sceneError;
            if (!TryBuildStartingSceneInfo(out startingScenes, out sceneError))
            {
                throw new InvalidOperationException(sceneError);
            }

            NetworkSceneManagerDefault sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();
            StartGameArgs args = new StartGameArgs
            {
                GameMode = createHost ? GameMode.Host : GameMode.Client,
                SessionName = _roomCode,
                PlayerCount = MaxPlayers,
                Scene = startingScenes,
                SceneManager = sceneManager,
                DisableRelayFallback = !createHost && _requireDirectRadmin
            };

            if (createHost)
            {
                args.Address = NetAddress.Any(port);
                args.CustomPublicAddress = NetAddress.CreateFromIpPort(hostIp, port);
            }

            StartGameResult result = await runner.StartGame(args);
            if (!result.Ok)
            {
                string detail = string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? result.ShutdownReason.ToString()
                    : result.ErrorMessage;
                _status = "Não foi possível " + (createHost ? "criar" : "entrar na") + " sala: " + detail;
                runner.RemoveCallbacks(this);
                _runner = null;
                await ShutdownAndDestroyRunner(runner);
                return;
            }

            _status = createHost
                ? "Host conectado. Compartilhe o código e o IP/porta Radmin com os clientes."
                : (_requireDirectRadmin
                    ? "Conectado: cliente exige caminho direto pela Radmin; relay desativado."
                    : "Conectado: Photon Cloud com relay de fallback permitido; não é necessário abrir a porta Radmin no roteador.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            _status = "Falha de conexão: " + exception.Message;
            runner.RemoveCallbacks(this);
            if (_runner == runner)
            {
                _runner = null;
            }
            await ShutdownAndDestroyRunner(runner);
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
        UnsubscribeFromCharacter();
        RestoreLocalOnlineOverrides();
        FusionRaceDeterministicRandom.Disable();

        if (runner != null)
        {
            runner.RemoveCallbacks(this);
            await ShutdownAndDestroyRunner(runner);
        }
    }

    private async System.Threading.Tasks.Task ShutdownAndDestroyRunner(NetworkRunner runner)
    {
        if (runner == null)
        {
            return;
        }

        try
        {
            if (runner.IsRunning)
            {
                await runner.Shutdown();
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Falha ao encerrar o NetworkRunner: " + exception.Message);
        }
        finally
        {
            if (runner != null)
            {
                Destroy(runner.gameObject);
            }
        }
    }

    private FusionRacePlayerState FindLocalPlayerState()
    {
        FusionRacePlayerState[] states = FindObjectsOfType<FusionRacePlayerState>();
        foreach (FusionRacePlayerState state in states)
        {
            if (state != null && state.Object != null && state.Runner == _runner &&
                state.Object.InputAuthority == _runner.LocalPlayer)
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
            if (state != null && state.Object != null && state.Runner == _runner && state.IsCaptain)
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
            if (state != null && state.Object != null && state.Runner == _runner)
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

        float width = Mathf.Max(245f, Mathf.Min(370f, Screen.width - 20f));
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

            GUILayout.BeginArea(new Rect(x, 60f, width, 500f), GUI.skin.box);
            GUILayout.Label("Corrida online — Photon Fusion 2 (até 3 jogadores)");
            GUILayout.Label("Todos informam o mesmo código da sala Photon.");
            _roomCode = GUILayout.TextField(_roomCode, 24);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Novo código"))
            {
                _roomCode = CreateRoomCode();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5f);
            GUILayout.Label("Configuração do anfitrião (Radmin VPN)");
            GUILayout.Label("IPv4 virtual do host (consulte no Radmin):");
            _radminIp = GUILayout.TextField(_radminIp, 15);
            GUILayout.Label("Use o IPv4 virtual Radmin. O anúncio via Fusion é experimental para IPs privados.");
            GUILayout.Label("Porta UDP do host:");
            _portText = GUILayout.TextField(_portText, 5);
            GUILayout.Label("CustomPublicAddress não garante rota Radmin; teste relay antes e libere UDP no firewall.");

            GUILayout.Space(5f);
            GUILayout.Label("Opção do cliente:");
            _requireDirectRadmin = GUILayout.Toggle(_requireDirectRadmin, "Exigir conexão direta Radmin (desativa relay)");
            GUILayout.Label(_requireDirectRadmin
                ? "Modo direto: clientes sem caminho UDP direto falharão; relay Photon está desativado."
                : "Modo padrão: Photon Cloud pode usar relay se a conexão Radmin direta não funcionar.");

            GUILayout.BeginHorizontal();
            GUI.enabled = !_isConnecting;
            if (GUILayout.Button(_isConnecting ? "Criando..." : "Criar sala (host)"))
            {
                ConnectAsHost();
            }
            if (GUILayout.Button(_isConnecting ? "Entrando..." : "Entrar na sala (cliente)"))
            {
                ConnectAsClient();
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_status))
            {
                GUILayout.Label(_status, GUILayout.Height(54f));
            }
            if (GUILayout.Button("Fechar"))
            {
                _showLobby = false;
            }
            GUILayout.EndArea();
            return;
        }

        GUILayout.BeginArea(new Rect(x, 12f, width, onFrontMenu ? 440f : 280f), GUI.skin.box);
        GUILayout.Label("CORRIDA ONLINE — SALA " + _roomCode);
        GUILayout.Label(_isHost ? "Papel: HOST (estado publicado pelo anfitrião)" : "Papel: CLIENTE");
        GUILayout.Label("Jogadores: " + GetConnectedPlayerCount() + "/" + MaxPlayers);
        if (_isHost)
        {
            GUILayout.Label("Endpoint anunciado: " + _radminIp + ":" + _portText + "/UDP. Clientes escolhem sua política de relay.");
        }
        else
        {
            GUILayout.Label(_requireDirectRadmin
                ? "Rede: Radmin direto obrigatório; relay desativado."
                : "Rede: Radmin direta preferida; relay Photon permitido.");
        }

        List<FusionRacePlayerState> players = GetPlayerStates();
        foreach (FusionRacePlayerState player in players)
        {
            string name = player.DisplayName.ToString();
            if (string.IsNullOrEmpty(name))
            {
                name = "Corredor";
            }
            string state = player.IsRunning ? "correndo" : (player.IsAlive ? "aguardando" : "eliminado");
            string collision = player.CollisionCount > 0 ? " — colisões " + player.CollisionCount + " (tipo " + player.LastCollisionType + ")" : string.Empty;
            GUILayout.Label(name + " — " + player.DistanceMeters + " m — " + state + collision);
        }

        FusionRacePlayerState captain = FindCaptain();
        bool raceStarted = captain != null && captain.RaceStarted;
        bool countdownActive = captain != null && captain.StartCountdown.IsRunning;
        if (raceStarted)
        {
            GUILayout.Label(_isSpectatingRace
                ? "A corrida já começou; você entrou como espectador."
                : "Largada publicada pelo host; distâncias e estado atualizados ao vivo.");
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
                    _localPlayer.RequestStartRace();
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

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        // Host Mode authority: clients never create their own replicated player state/avatar.
        if (!runner.IsServer || runner != _runner)
        {
            return;
        }

        FusionRacePlayerState[] foundStates = FindObjectsOfType<FusionRacePlayerState>();
        List<FusionRacePlayerState> existingStates = new List<FusionRacePlayerState>();
        foreach (FusionRacePlayerState state in foundStates)
        {
            if (state != null && state.Object != null && state.Runner == runner)
            {
                existingStates.Add(state);
            }
        }
        if (existingStates.Count >= MaxPlayers)
        {
            _status = "A sala atingiu o limite de três jogadores.";
            return;
        }

        bool captainAlreadyExists = false;
        foreach (FusionRacePlayerState existingState in existingStates)
        {
            if (existingState != null && existingState.IsCaptain)
            {
                captainAlreadyExists = true;
                break;
            }
        }

        bool isCaptain = !captainAlreadyExists && player == runner.LocalPlayer;
        int seed = isCaptain ? Guid.NewGuid().GetHashCode() : 0;
        GameObject prefab = Resources.Load<GameObject>(PlayerPrefabResourcePath);
        if (prefab == null)
        {
            _status = "O prefab de corredor não está disponível em Resources.";
            return;
        }

        NetworkObject playerObject = runner.Spawn(prefab.GetComponent<NetworkObject>(), Vector3.zero,
            Quaternion.identity, player);
        if (playerObject == null)
        {
            _status = "O host não conseguiu criar o estado do jogador.";
            return;
        }

        FusionRacePlayerState playerState = playerObject.GetComponent<FusionRacePlayerState>();
        if (playerState != null)
        {
            playerState.InitializeOnHost(isCaptain, seed);
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (!runner.IsServer || runner != _runner)
        {
            return;
        }

        FusionRacePlayerState[] states = FindObjectsOfType<FusionRacePlayerState>();
        foreach (FusionRacePlayerState state in states)
        {
            if (state != null && state.Object != null && state.Runner == runner && state.Object.InputAuthority == player)
            {
                runner.Despawn(state.Object);
            }
        }
    }

    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        if (runner == _runner)
        {
            _runner = null;
            _localPlayer = null;
            _localRaceStarted = false;
            UnsubscribeFromCharacter();
            RestoreLocalOnlineOverrides();
            FusionRaceDeterministicRandom.Disable();
            if (!_isConnecting)
            {
                _status = "A sala foi encerrada: " + shutdownReason + ". Crie uma nova conexão para jogar.";
            }
            Destroy(runner.gameObject);
        }
    }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        _status = "Desconectado do host: " + reason + ".";
    }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        _status = "Falha de conexão com " + remoteAddress + ": " + reason + ".";
    }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

    private static string CreateRoomCode()
    {
        return UnityEngine.Random.Range(100000, 1000000).ToString();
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
