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

## Graphics review

GraphicsPresetRuntime and coin logic are unchanged from the baseline. The graphics
runtime scans active renderers/particles every two seconds, and static dictionaries
retain destroyed objects. These pre-existing issues warrant separate profiling,
but changing them would confound this targeted regression repair.

## Validation performed

- Parsed seven changed C# source files with the tree-sitter C# grammar: no syntax errors.
- Confirmed CustomGameSettings equals baseline and each timer class is unique.
- Confirmed script meta presence and removal of the legacy bootstrap/Event.Use calls.
- Reviewed diff and git diff --check.

These checks are NOT C# compilation, Unity import, Play Mode, or iOS/Android/Windows tests.
No Unity Editor, Unity managed reference assemblies, C# compiler, Xcode or devices
are available in this workspace. No runtime stability claim is made.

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
7. Recheck all graphics presets, coin brightness and glow-only mode, then profile
   allocations and inspect camera behavior on a physical device.

The disable define is a diagnostic option only, not enabled in the committed project.
