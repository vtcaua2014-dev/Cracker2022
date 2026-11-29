using UnityEngine;

// Compatibility tombstone: preserve the script GUID for older scenes and prefabs.
// DeviceTimerIdentifier is now the only automatic timer owner.
public sealed class MovableStopwatchOverlay : MonoBehaviour
{
    private void Awake() { enabled = false; Destroy(this); }
}
