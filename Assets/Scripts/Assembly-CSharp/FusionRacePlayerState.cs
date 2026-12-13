using Fusion;
using UnityEngine;

/// <summary>
/// Host-authored room state and a visual proxy for a locally simulated legacy-game character.
/// This publishes a validated snapshot; it does not make the legacy game physics authoritative.
/// </summary>
public sealed class FusionRacePlayerState : NetworkBehaviour
{
    [Networked] public NetworkString<_32> DisplayName { get; set; }
    [Networked] public NetworkBool IsReady { get; set; }
    [Networked] public int DistanceMeters { get; set; }
    [Networked] public NetworkBool IsRunning { get; set; }
    [Networked] public NetworkBool IsAlive { get; set; }
    [Networked] public int CharacterIndex { get; set; }
    [Networked] public int CollisionCount { get; set; }
    [Networked] public int LastCollisionType { get; set; }
    [Networked] public Vector3 PublishedPosition { get; set; }
    [Networked] public Quaternion PublishedRotation { get; set; }
    [Networked] public NetworkBool IsCaptain { get; set; }
    [Networked] public NetworkBool RaceStarted { get; set; }
    [Networked] public TickTimer StartCountdown { get; set; }
    [Networked] public int RaceSeed { get; set; }
    [Networked] public NetworkString<_32> AnimationName { get; set; }
    [Networked] public NetworkBool HasHoverboard { get; set; }
    [Networked] public NetworkBool HasJetpack { get; set; }
    [Networked] public NetworkBool HasSuperSneakers { get; set; }
    [Networked] public NetworkBool HasCoinMagnet { get; set; }

    private const int MaximumMeters = 10000000;
    private const int MaximumCollisionCount = 10000000;
    private const int MaximumCharacterIndex = 15;
    private const int MaximumCollisionType = 16;
    private const float MaximumPositionMagnitude = 1000000f;
    private const float MaximumSnapshotSpeed = 1000f;
    private const float SnapshotPositionTolerance = 120f;

    private Renderer[] _visualRenderers;
    private Collider[] _avatarColliders;
    private Animation _proxyAnimation;
    private CharacterModel _proxyCharacterModel;
    private int _lastAppliedCharacterIndex = -1;
    private string _lastAppliedAnimationName = string.Empty;
    private float _lastAcceptedSnapshotTime;
    private bool _hasAcceptedRunningSnapshot;

    public override void Spawned()
    {
        _visualRenderers = GetComponentsInChildren<Renderer>(true);
        _avatarColliders = GetComponents<Collider>();
        _proxyCharacterModel = GetComponentInChildren<CharacterModel>(true);
        _proxyAnimation = GetComponentInChildren<Animation>(true);

        if (Object.HasStateAuthority)
        {
            DisplayName = $"Corredor {Object.InputAuthority.PlayerId}";
            IsReady = false;
            DistanceMeters = 0;
            IsRunning = false;
            IsAlive = true;
            CharacterIndex = 0;
            CollisionCount = 0;
            LastCollisionType = 0;
            PublishedPosition = transform.position;
            PublishedRotation = transform.rotation;
            AnimationName = "run";
            HasHoverboard = false;
            HasJetpack = false;
            HasSuperSneakers = false;
            HasCoinMagnet = false;
        }

        // The local legacy Character remains visible and locally simulated. Its network proxy is hidden.
        if (Object.InputAuthority == Runner.LocalPlayer)
        {
            SetProxyVisible(false);
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        if (IsCaptain && StartCountdown.IsRunning && StartCountdown.Expired(Runner))
        {
            RaceStarted = true;
            StartCountdown = default;
        }
    }

    public override void Render()
    {
        if (Object == null || Object.InputAuthority == Runner.LocalPlayer)
        {
            return;
        }

        int characterIndex = Mathf.Clamp(CharacterIndex, 0, MaximumCharacterIndex);
        if (_lastAppliedCharacterIndex != characterIndex)
        {
            if (_proxyCharacterModel == null)
            {
                _proxyCharacterModel = GetComponentInChildren<CharacterModel>(true);
            }
            if (_proxyCharacterModel == null)
            {
                return;
            }

            _proxyCharacterModel.ChangeCharacterModel(((Characters.CharacterType)characterIndex).ToString());
            _proxyCharacterModel.StartIdleAnimations();
            _lastAppliedCharacterIndex = characterIndex;
            _proxyAnimation = GetComponentInChildren<Animation>(true);
            _lastAppliedAnimationName = string.Empty;
        }

        ApplyRemotePowerupVisuals();
        ApplyRemoteAnimation();
    }

    private void ApplyRemotePowerupVisuals()
    {
        if (_proxyCharacterModel == null)
        {
            _proxyCharacterModel = GetComponentInChildren<CharacterModel>(true);
        }
        if (_proxyCharacterModel == null)
        {
            return;
        }
        if (_proxyCharacterModel.meshHoverboard != null)
        {
            _proxyCharacterModel.meshHoverboard.enabled = HasHoverboard;
        }
        if (_proxyCharacterModel.meshJetpack != null)
        {
            _proxyCharacterModel.meshJetpack.enabled = HasJetpack;
        }
        if (_proxyCharacterModel.meshSuperSneaker != null)
        {
            _proxyCharacterModel.meshSuperSneaker.enabled = HasSuperSneakers;
        }
        if (_proxyCharacterModel.meshCoinMagnet != null)
        {
            _proxyCharacterModel.meshCoinMagnet.enabled = HasCoinMagnet;
        }
    }

    private void ApplyRemoteAnimation()
    {
        if (_proxyAnimation == null)
        {
            _proxyAnimation = GetComponentInChildren<Animation>(true);
        }
        if (_proxyAnimation == null)
        {
            return;
        }

        string animationName = (string)AnimationName;
        if (string.IsNullOrEmpty(animationName) || animationName == _lastAppliedAnimationName)
        {
            return;
        }

        _lastAppliedAnimationName = animationName;
        AnimationState state = _proxyAnimation[animationName];
        if (state == null)
        {
            return;
        }

        _proxyAnimation.CrossFade(animationName, 0.12f);
    }

    public void InitializeOnHost(bool isCaptain, int seed)
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            return;
        }

        IsCaptain = isCaptain;
        RaceSeed = isCaptain ? seed : 0;
        IsReady = false;
        RaceStarted = false;
        StartCountdown = default;
    }

    public void SetReady(bool ready)
    {
        if (Object == null)
        {
            return;
        }

        if (Object.HasStateAuthority && !RaceStarted && !StartCountdown.IsRunning)
        {
            IsReady = ready;
        }
        else if (Object.HasInputAuthority)
        {
            RPC_RequestReady(ready);
        }
    }

    public void SubmitLocalSnapshot(Vector3 position, Quaternion rotation, int meters, bool isRunning,
        bool isAlive, int characterIndex, int collisionCount, int lastCollisionType, string animationName,
        bool hasHoverboard, bool hasJetpack, bool hasSuperSneakers, bool hasCoinMagnet)
    {
        if (Object == null || (!Object.HasInputAuthority && !Object.HasStateAuthority))
        {
            return;
        }

        NetworkString<_32> networkAnimationName = IsSafeAnimationName(animationName)
            ? new NetworkString<_32>(animationName)
            : new NetworkString<_32>("run");

        if (Object.HasStateAuthority)
        {
            ApplySnapshot(position, rotation, meters, isRunning, isAlive, characterIndex,
                collisionCount, lastCollisionType, networkAnimationName, hasHoverboard, hasJetpack,
                hasSuperSneakers, hasCoinMagnet);
        }
        else
        {
            RPC_SubmitSnapshot(position, rotation, meters, isRunning, isAlive, characterIndex,
                collisionCount, lastCollisionType, networkAnimationName, hasHoverboard, hasJetpack,
                hasSuperSneakers, hasCoinMagnet);
        }
    }

    public void RequestStartRace()
    {
        if (Object != null && Object.HasStateAuthority)
        {
            BeginRaceCountdown();
        }
        else if (Object != null && Object.HasInputAuthority)
        {
            RPC_RequestStartRace();
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_RequestReady(bool ready)
    {
        if (Object.HasStateAuthority && !RaceStarted && !StartCountdown.IsRunning)
        {
            IsReady = ready;
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_RequestStartRace()
    {
        if (Object.HasStateAuthority)
        {
            BeginRaceCountdown();
        }
    }

    private void BeginRaceCountdown()
    {
        if (!IsCaptain || RaceStarted || StartCountdown.IsRunning)
        {
            return;
        }
        if (!AllConnectedPlayersAreReady())
        {
            return;
        }

        StartCountdown = TickTimer.CreateFromSeconds(Runner, 3f);
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_SubmitSnapshot(Vector3 position, Quaternion rotation, int meters, bool isRunning,
        bool isAlive, int characterIndex, int collisionCount, int lastCollisionType, NetworkString<_32> animationName,
        bool hasHoverboard, bool hasJetpack, bool hasSuperSneakers, bool hasCoinMagnet)
    {
        if (Object.HasStateAuthority)
        {
            ApplySnapshot(position, rotation, meters, isRunning, isAlive, characterIndex,
                collisionCount, lastCollisionType, animationName, hasHoverboard, hasJetpack,
                hasSuperSneakers, hasCoinMagnet);
        }
    }

    private void ApplySnapshot(Vector3 position, Quaternion rotation, int meters, bool isRunning,
        bool isAlive, int characterIndex, int collisionCount, int lastCollisionType, NetworkString<_32> animationName,
        bool hasHoverboard, bool hasJetpack, bool hasSuperSneakers, bool hasCoinMagnet)
    {
        if (!Object.HasStateAuthority || !IsFinite(position) || position.sqrMagnitude > MaximumPositionMagnitude * MaximumPositionMagnitude)
        {
            return;
        }

        if (!IsFinite(rotation.x) || !IsFinite(rotation.y) || !IsFinite(rotation.z) || !IsFinite(rotation.w))
        {
            return;
        }

        float rotationMagnitude = rotation.x * rotation.x + rotation.y * rotation.y + rotation.z * rotation.z + rotation.w * rotation.w;
        if (rotationMagnitude < 0.0001f || rotationMagnitude > 100f)
        {
            return;
        }

        // This is a plausibility filter, not authoritative physics: the legacy game still simulates locally.
        if (IsRunning && isRunning && _hasAcceptedRunningSnapshot)
        {
            float elapsed = Mathf.Max(Time.unscaledTime - _lastAcceptedSnapshotTime, 0.25f);
            float maximumDisplacement = SnapshotPositionTolerance + MaximumSnapshotSpeed * elapsed;
            if ((position - PublishedPosition).sqrMagnitude > maximumDisplacement * maximumDisplacement ||
                meters < DistanceMeters - 5)
            {
                return;
            }
        }

        // Sanitize client-provided values before the host publishes them to every peer.
        position.x = Mathf.Clamp(position.x, -MaximumPositionMagnitude, MaximumPositionMagnitude);
        position.y = Mathf.Clamp(position.y, -MaximumPositionMagnitude, MaximumPositionMagnitude);
        position.z = Mathf.Clamp(position.z, -MaximumPositionMagnitude, MaximumPositionMagnitude);
        rotation = rotation.normalized;
        meters = Mathf.Clamp(meters, 0, MaximumMeters);
        if (!isAlive)
        {
            isRunning = false;
        }
        characterIndex = Mathf.Clamp(characterIndex, 0, MaximumCharacterIndex);
        collisionCount = Mathf.Clamp(collisionCount, 0, MaximumCollisionCount);
        lastCollisionType = Mathf.Clamp(lastCollisionType, 0, MaximumCollisionType);

        PublishedPosition = position;
        PublishedRotation = rotation;
        DistanceMeters = meters;
        IsRunning = isRunning;
        IsAlive = isAlive;
        CharacterIndex = characterIndex;
        int previousCollisionCount = CollisionCount;
        CollisionCount = Mathf.Max(previousCollisionCount, collisionCount);
        if (collisionCount > previousCollisionCount)
        {
            LastCollisionType = lastCollisionType;
        }
        if (IsSafeAnimationName((string)animationName))
        {
            AnimationName = animationName;
        }
        HasHoverboard = hasHoverboard;
        HasJetpack = hasJetpack;
        HasSuperSneakers = hasSuperSneakers;
        HasCoinMagnet = hasCoinMagnet;

        _lastAcceptedSnapshotTime = Time.unscaledTime;
        _hasAcceptedRunningSnapshot = isRunning;

        // NetworkTransform runs under State Authority, so only the host moves this proxy transform.
        transform.position = position;
        transform.rotation = rotation;
    }

    private static bool IsSafeAnimationName(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 31)
        {
            return false;
        }
        for (int i = 0; i < value.Length; i++)
        {
            char character = value[i];
            if (!((character >= 'a' && character <= 'z') ||
                  (character >= 'A' && character <= 'Z') ||
                  (character >= '0' && character <= '9') ||
                  character == '_' || character == ' '))
            {
                return false;
            }
        }
        return true;
    }

    private bool AllConnectedPlayersAreReady()
    {
        int connectedPlayerCount = 0;
        foreach (PlayerRef player in Runner.ActivePlayers)
        {
            connectedPlayerCount++;
        }

        if (connectedPlayerCount < 2 || connectedPlayerCount > 3)
        {
            return false;
        }

        int matchingStateCount = 0;
        FusionRacePlayerState[] playerStates = FindObjectsOfType<FusionRacePlayerState>();
        foreach (FusionRacePlayerState playerState in playerStates)
        {
            if (playerState == null || playerState.Object == null || playerState.Runner != Runner)
            {
                continue;
            }

            matchingStateCount++;
            if (!playerState.IsReady)
            {
                return false;
            }
        }

        return matchingStateCount == connectedPlayerCount;
    }

    private void SetProxyVisible(bool visible)
    {
        if (_visualRenderers != null)
        {
            foreach (Renderer renderer in _visualRenderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = visible;
                }
            }
        }

        // The collider belongs to this proxy, not to the legacy CharacterController.
        if (_avatarColliders != null)
        {
            foreach (Collider avatarCollider in _avatarColliders)
            {
                if (avatarCollider != null)
                {
                    avatarCollider.enabled = visible;
                }
            }
        }
    }

    private static bool IsFinite(Vector3 value)
    {
        return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
