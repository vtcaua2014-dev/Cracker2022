using Fusion;
using UnityEngine;

/// <summary>
/// Replicates one participant's ready state and distance for the online score race.
/// The existing runner gameplay remains local; Fusion synchronizes the race state.
/// </summary>
public sealed class FusionRacePlayerState : NetworkBehaviour
{
    [Networked] public NetworkString<_32> DisplayName { get; set; }
    [Networked] public NetworkBool IsReady { get; set; }
    [Networked] public int DistanceMeters { get; set; }
    [Networked] public NetworkBool IsRunning { get; set; }
    [Networked] public NetworkBool IsCaptain { get; set; }
    [Networked] public NetworkBool RaceStarted { get; set; }
    [Networked] public TickTimer StartCountdown { get; set; }

    public override void Spawned()
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        DisplayName = $"Corredor {Runner.LocalPlayer.PlayerId}";
        IsReady = false;
        DistanceMeters = 0;
        IsRunning = false;
        RaceStarted = false;
        StartCountdown = default;
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
        {
            return;
        }

        // In Shared Mode each participant owns their player object. The current
        // Shared Mode Master Client acts as the race captain.
        IsCaptain = Runner.IsSharedModeMasterClient;

        if (IsCaptain && StartCountdown.IsRunning && StartCountdown.Expired(Runner))
        {
            RaceStarted = true;
            StartCountdown = default;
        }
    }

    public void SetReady(bool ready)
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            return;
        }

        IsReady = ready;
    }

    public void UpdateLocalRun(int distanceMeters, bool isRunning)
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            return;
        }

        DistanceMeters = Mathf.Max(0, distanceMeters);
        IsRunning = isRunning;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_RequestStartRace()
    {
        if (!Object.HasStateAuthority || !IsCaptain || RaceStarted || StartCountdown.IsRunning)
        {
            return;
        }

        if (!AllConnectedPlayersAreReady())
        {
            return;
        }

        StartCountdown = TickTimer.CreateFromSeconds(Runner, 3f);
    }

    private bool AllConnectedPlayersAreReady()
    {
        int connectedPlayerCount = 0;
        foreach (PlayerRef player in Runner.ActivePlayers)
        {
            connectedPlayerCount++;
        }

        if (connectedPlayerCount < 2)
        {
            return false;
        }

        FusionRacePlayerState[] playerStates = FindObjectsOfType<FusionRacePlayerState>();
        if (playerStates.Length < connectedPlayerCount)
        {
            return false;
        }

        foreach (FusionRacePlayerState playerState in playerStates)
        {
            if (playerState == null || !playerState.IsReady)
            {
                return false;
            }
        }

        return true;
    }
}
