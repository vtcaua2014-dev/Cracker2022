using UnityEngine;

// Sole owner of the built-in timer overlays. No external app or native plugin is loaded.
[DisallowMultipleComponent]
public sealed class DeviceTimerIdentifier : MonoBehaviour
{
    private static DeviceTimerIdentifier instance;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
#if !CRACKER_DISABLE_DEVICE_TIMERS
        if (Application.platform != RuntimePlatform.IPhonePlayer &&
            Application.platform != RuntimePlatform.Android &&
            Application.platform != RuntimePlatform.WindowsPlayer &&
            Application.platform != RuntimePlatform.WindowsEditor) return;
        DeviceTimerIdentifier[] existing = Object.FindObjectsOfType<DeviceTimerIdentifier>(true);
        if (existing.Length > 0)
        {
            DeviceTimerIdentifier owner = instance != null ? instance : existing[0];
            owner.Configure();
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == owner) continue;
                existing[i].RemoveTimerComponents();
                Destroy(existing[i]);
            }
            return;
        }
        new GameObject("DeviceTimerIdentifier").AddComponent<DeviceTimerIdentifier>();
#endif
    }

    private void Awake() { Configure(); }
    private void Configure()
    {
        if (instance != null && instance != this)
        {
            RemoveTimerComponents();
            enabled = false;
            Destroy(this);
            return;
        }
        instance = this;
        if (transform.parent == null) DontDestroyOnLoad(gameObject);
        System.Type selected = null;
#if !CRACKER_DISABLE_DEVICE_TIMERS
        switch (Application.platform)
        {
            case RuntimePlatform.IPhonePlayer: selected = typeof(LiveSplitTimer); break;
            case RuntimePlatform.Android: selected = typeof(FloatingStopwatch); break;
            case RuntimePlatform.WindowsPlayer:
            case RuntimePlatform.WindowsEditor: selected = typeof(Chrono); break;
        }
#endif
        DeviceStopwatchBase kept = null;
        foreach (DeviceStopwatchBase timer in GetComponents<DeviceStopwatchBase>())
        {
            if (timer.GetType() == selected && kept == null) kept = timer;
            else { timer.enabled = false; Destroy(timer); }
        }
        if (selected != null && kept == null) gameObject.AddComponent(selected);
    }
    private void RemoveTimerComponents()
    {
        foreach (DeviceStopwatchBase timer in GetComponents<DeviceStopwatchBase>())
        { timer.enabled = false; Destroy(timer); }
    }
    private void OnDestroy() { if (instance == this) instance = null; }
}
