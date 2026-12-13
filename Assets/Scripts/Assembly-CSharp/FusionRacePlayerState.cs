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

    private const int MaximumMeters = 10000000;
    private const int MaximumCollisionCount = 10000000;
    private const int MaximumCharacterIndex = 15;
    private const int MaximumCollisionType = 16;
    private const float MaximumPositionMagnitude = 1000000f;

    private Renderer[] _visualRenderers;
    private Collider[] _avatarColliders;
    private int _lastAppliedCharacterIndex = -1;

    public override void Spawned()
    {
        _visualRenderers = GetComponentsInChildren<Renderer>(true);
        _avatarColliders = GetComponents<Collider>();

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
        if (_lastAppliedCharacterIndex == characterIndex)
        {
            return;
        }

        CharacterModel characterModel = GetComponentInChildren<CharacterModel>(true);
        if (characterModel == null)
        {
            return;
        }

        characterModel.ChangeCharacterModel(((Characters.CharacterType)characterIndex).ToString());
        characterModel.StartIdleAnimations();
        _lastAppliedCharacterIndex = characterIndex;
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
        bool isAlive, int characterIndex, int collisionCount, int lastCollisionType)
    {
        if (Object == null || (!Object.HasInputAuthority && !Object.HasStateAuthority))
        {
            return;
        }

        if (Object.HasStateAuthority)
        {
            ApplySnapshot(position, rotation, meters, isRunning, isAlive, characterIndex,
                collisionCount, lastCollisionType);
        }
        else
        {
            RPC_SubmitSnapshot(position, rotation, meters, isRunning, isAlive, characterIndex,
                collisionCount, lastCollisionType);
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
        bool isAlive, int characterIndex, int collisionCount, int lastCollisionType)
    {
        if (Object.HasStateAuthority)
        {
            ApplySnapshot(position, rotation, meters, isRunning, isAlive, characterIndex,
                collisionCount, lastCollisionType);
        }
    }

    private void ApplySnapshot(Vector3 position, Quaternion rotation, int meters, bool isRunning,
        bool isAlive, int characterIndex, int collisionCount, int lastCollisionType)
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
        CollisionCount = Mathf.Max(CollisionCount, collisionCount);
        LastCollisionType = lastCollisionType;

        // NetworkTransform runs under State Authority, so only the host moves this proxy transform.
        transform.position = position;
        transform.rotation = rotation;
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
