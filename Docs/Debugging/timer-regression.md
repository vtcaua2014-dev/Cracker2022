# Timer regression investigation

Baseline: 5fea417. Suspects: 058a021 and 5ff426c. Unity: 2022.3.62f3.

## Evidence and fix

The suspect diff adds a second startup path while MovableStopwatchOverlay still
has an AfterSceneLoad bootstrap. Supported devices therefore receive two timer
hosts, two input handlers and two overlays. This duplication is confirmed by
source; it has not been reproduced on a device here. No crash log was supplied,
so duplication is not proof of the cause of a crash or freeze.

DeviceStopwatchBase also consumed IMGUI mouse events and created GUIStyle objects
on repaint. These are interference/allocation risks, not confirmed crash causes.

CustomGameSettings is restored byte-for-byte to 5fea417. DeviceTimerIdentifier
now owns a separate AfterSceneLoad bootstrap. iOS selects LiveSplitTimer, Android
FloatingStopwatch, Windows player/editor Chrono; other platforms create no host.
Each component has its own script and stable meta. Duplicate owner components
retire only timer components, never shared scene GameObjects. Dedicated root
hosts persist; no scene or camera transforms are modified. The old overlay script
GUID is retained as a compatibility tombstone, without an automatic bootstrap.

Q toggles, R resets (R wins if both are pressed). Touch taps and double taps retain
the same semantics. Drag tracks the initiating finger and canceled/focus-lost
input cannot toggle the watch. Input is observed, never consumed; gameplay can
still see the same touch. GUI styles are cached, owned textures destroyed, and
Chrono no longer allocates a digit array on each GUI callback.

## Graphics and coin follow-up

The coin prefab uses PickupDefault to turn its mesh and glow on during activation.
Coin.ApplyVisualSettings previously ran as a separate TrackObject callback, so the
callback order could re-enable the normal coin mesh after Only Glow filtered it.
Glow.SetVisible also depended on its Awake having already cached the child renderer.
PickupDefault now records its actual visibility and reapplies the coin setting after
each standard visibility change; Glow resolves its renderer lazily. This preserves
hidden/picked-up coins while keeping the Only Glow preference consistent.

The train atlas material used Unity's Unlit/Texture shader, so it ignored scene
lighting and shadows. TrainLitMobile uses the same atlas with mobile Blinn-Phong
lighting, fog and a shadow-caster pass. High/Ultra now enable cast/receive shadows
only on renderers using this train shader; Low/Potato keep them disabled. The scene's
existing fog and directional light provide the depth/background and shadow source.
Pooled track chunks get their current preset when placed. GraphicsPresetRuntime no
longer rescans the whole scene every two seconds; it applies globally on scene/preset
changes and locally to newly placed track chunks. Weak caches do not retain destroyed
renderers or particle systems.

## Timer follow-up

Chrono now has a compact digital display based on the provided Chrono 4 APK's style.
LiveSplit remains a compact elapsed-time display, with centisecond timing and no
split list. FloatingStopwatch.cs was left unchanged as requested. The Android APK
is not embedded in the Unity player.

The provided Chrono 4.0 APK identifies itself as `com.robsuu.chrono`; its compiled
classes contain `FloatingTimerService` and a rolling-text view. This is Android
bytecode, not a Unity C# library, so only its compact timer presentation was used as
reference. The official [LiveSplit repository](https://github.com/LiveSplit/LiveSplit)
is MIT-licensed and documents a Windows desktop application built with .NET Framework
4.8.1; this player therefore keeps a small Unity stopwatch display instead of
bundling the full application. The similarly named [Floating Stopwatch Timer listing
on Google Play](https://play.google.com/store/apps/details?id=de.jentsch.floatingstopwatch)
describes a movable/resizable overlay, color themes, analog/digital styles, and
notification controls. Those are capabilities of the Android app, not changes made
to the in-game FloatingStopwatch component.

## Validation performed

- Reviewed the coin prefab's renderer and Glow references and traced activation order
  through PickupDefault and TrackObject.
- Confirmed trains.mat referenced Unlit/Texture, and the active scene has fog plus a
  directional light while train renderers originally disabled cast/receive shadows.
- Reviewed the timer APK archive and the official LiveSplit README/repository.
- `git diff --check` passed.

No Unity Editor import/build, Play Mode, shader compilation, or device testing was
available for this follow-up. No runtime correctness or FPS improvement is claimed.

## Required Unity/device verification

1. Compile/import with Unity 2022.3.62f3; preserve and inspect Console errors.
2. Define CRACKER_DISABLE_DEVICE_TIMERS and start a run: verify menus, movement,
   collisions, graphics and coin settings against 5fea417. Remove the define.
3. On each target OS, inspect exactly one DeviceTimerIdentifier root and one
   appropriate timer component; no Movable Stopwatch Overlay host should appear.
4. Q starts/pauses once per press; R resets while running or paused. Test each
   concrete component independently in an otherwise empty test scene.
5. Tap starts/pauses, double tap resets, drag moves, canceled touches do nothing;
   a second finger must not steal a drag. Verify gameplay input still responds.
6. Reload/change scenes repeatedly and refocus/background the app. Confirm timer
   time persists, only one host exists, and no missing scripts/null exceptions.
7. Cycle Only Glow while coins are active, hidden, picked up and reactivated; verify
   normal mesh/glow visibility, brightness, pickup collision and coin counting.
8. Compare all four graphics presets. Confirm trains receive light/fog and cast/receive
   shadows only in High/Ultra, then profile draw calls, GPU time and mobile battery use.

The disable define is a diagnostic option only, not enabled in the committed project.
