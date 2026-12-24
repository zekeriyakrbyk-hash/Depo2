# Depo2 Unity Migration Audit

Date: 2026-12-24

## Current architecture (verified from main)

- Android launcher is currently a Capacitor Android application (package ID `com.neonsprint.threed`).
- The app's web entry point loads `/src/main.js`, which imports Three.js, Capacitor Geolocation, Capacitor AdMob, RevenueCat and the web UI.
- `package.json` builds the Vite application and runs `npx cap sync android` before the Android Gradle bundle task.
- Unity C# scripts exist under `Assets/Scripts`, but this does not yet make Unity the Android app's runtime.
- `ProjectSettings/ProjectVersion.txt` and the earlier `ProjectSettings/Project version.txt` both exist; the full Unity-generated settings set and a committed Unity scene are still absent.
- `Packages/manifest.json` currently lists only basic Unity modules (audio, physics, UI and UnityWebRequest modules). No Unity Ads/Google Mobile Ads Unity package is configured.
- The existing Unity scene setup is an Editor menu action; it must be run and verified in a real Unity Editor before a scene can be considered valid. The setup now explicitly selects the legacy Input Manager for touch/keyboard calls, preserves the Android application ID `com.neonsprint.threed`, and attaches `NeonAudioSettings`.

## Migration boundary

Do not simply delete the Three.js/Capacitor files or change the Android launcher class by hand. A correct migration requires a Unity Android export/build (or a deliberately configured Unity-as-a-Library integration), followed by wiring the existing Android package ID, app lifecycle, permissions, audio, location, purchases and ads into that Unity build.

The existing web implementation is the current feature reference. Port and validate its gameplay and systems in stages before disabling the old runtime:
1. Core runner, camera, road/environment, obstacle and collectible loop.
2. Menu, HUD, pause/restart, cosmetics/store and local save data.
3. Radio/location/audio behaviour and mobile lifecycle.
4. AdMob consent, app ID, ad unit IDs, interstitial placements and rewarded callback flow using a Unity-compatible SDK.
5. RevenueCat purchase flow, only after confirming the correct Unity SDK and product configuration.
6. Android manifest, device ABI, SDK targets, AAB signing and Play Console internal testing.

## Release and security checks

- The Android Gradle app configuration was last audited with application ID `com.neonsprint.threed`, min SDK 26, compile SDK 36, target SDK 35, version code 30 and version name 1.1.1; re-check these values before release.
- The Android AAB workflow was subsequently hardened to require upload-signing secrets and fail rather than emit an unsigned release bundle. The hardened workflow has not yet been run; a successful build and signature verification must be confirmed from an actual Actions run.
- A keystore file is currently tracked inside the repository. If this repository is public, treat that upload key as exposed: restrict/remove public access and arrange an upload-key reset through Play Console where applicable. Do not commit passwords or new private keys. Preserve the Play App Signing app-signing key; an upload-key reset is a separate operation.
- Never print keystore contents, passwords, aliases or secret values in logs or reports.

## Validation status

No Unity Editor compilation, scene-open test, Android device test, signed AAB validation, or live AdMob display test has been performed. These remain pending. A broader folder-by-folder review is recorded in `docs/DEPO2_FULL_REPOSITORY_AUDIT.md`.


## Additional Unity work (2026-12-25)

- Added `NeonRuntimeUI` for a responsive starter HUD, run/pause controls, cosmetic store, daily outfit claim, automatic radio panel, volume and vibration settings.
- Connected cosmetic changes to the runner and added alternate stream retries plus global radio fallback.
- Reused obstacle materials and set a 60 FPS target for the mobile prototype.
- Added `NeonProjectValidator` and `NeonAndroidBuild` Editor menu commands. A manual GameCI development APK workflow exists and requires a valid `UNITY_LICENSE` secret.
- The Unity Editor has not yet run these menus; no Unity C# compile, Android test APK, device test, or Unity AAB is claimed as successful.

- Added procedural city and bamboo forest environment roots; the environment controller alternates themes every five levels and updates fog/sky colors.
- The Capacitor release workflow now refuses to create an unsigned release AAB and runs a signature verification step. This workflow change itself has not yet been run in GitHub Actions.


## Three.js-to-Unity port progress (2026-12-25)

- NeonWorldVisuals: night sky, moon, bounded star field, moving neon portal frames, and level-based color palettes.
- NeonGameManager: Three.js-style obstacle cadence and lane patterns, crystal lines on alternate lanes, powered-jump pickups, timed magnet pickups, 12-second magnet collection, level progression and increasing run speed.
- NeonRunnerController: powered jump action and runner-side sound triggers.
- NeonAudioManager: procedural jump, crystal, pickup, impact, level-up and game-over sound effects, with a separate AudioSource from the radio stream.
- Guard-and-dog pursuit visual that appears after collisions and closes distance as collision count increases.
- Scene generator attaches the new world visuals and gameplay audio components.

## Remaining migration work — not complete

- The Three.js renderer's full detailed character mesh, animated clothing/hair, lighting/shadows, road/building scrolling and adaptive pixel-ratio system are not yet fully reproduced in Unity.
- Unity radio still needs end-to-end location permission handling, reliable station discovery on Android, playback testing and lifecycle/background handling.
- AdMob is not yet integrated with a Unity-compatible SDK; rewarded continue and interstitial callbacks are not yet connected.
- Google Play Billing / RevenueCat Unity purchase validation and product acknowledgement are not yet integrated. The existing store currently uses local crystal/cosmetic data only.
- Unity input tilt mode, full UI parity, persistent progress edge cases, notification scheduling, analytics/diagnostics and consent flows need porting.
- Assets/Scenes/Main.unity still needs to be generated by running the Unity Editor menu. The project has not been compiled by Unity or built/tested on an Android device.
- The manual GameCI Unity APK workflow requires a valid UNITY_LICENSE secret and has not been run.
- The Capacitor AAB signing hardening workflow has not been rerun after its latest change. A Unity APK development artifact is not a Play-ready AAB.

These are explicit outstanding tasks, not features claimed as complete.


## Additional implementation pass (2026-12-25)

- Fixed the Unity manager's audio reference resolution and removed the placeholder capsule renderer so the procedural runner model is not obscured.
- Added touch, keyboard and optional accelerometer tilt controls with saved control mode/sensitivity; top HUD touches are excluded from swipe handling.
- Store/radio/settings overlays now pause the run while open and resume only when the overlay itself paused the run.
- Radio search now begins when the radio panel is opened, requests Android fine-location permission at runtime, falls back to global music search, and requests stream audio with automatic type detection.
- Added optional Android Internet/network/location permissions; location hardware is explicitly not required for device compatibility.
- Added a recycled city/forest scenery system with moving lane markings, buildings, street lamps and bamboo rows, driven by the live run speed.
- Updated the Unity project validator to include the newly added world, audio, scenery and Android manifest files.

Still pending: actual Unity Editor compilation, scene generation, Android build, physical-device tests, and Unity-compatible ad/purchase SDK integration. No successful Unity APK/AAB is claimed.


## HUD and Android lifecycle pass (2026-12-25)

- Runtime HUD now anchors its layout inside Android's reported safe area to reduce overlap with display cutouts and system bars.
- Menu, paused and game-over states are visually distinguished; game-over offers a restart action and shows the best saved score.
- Game manager exposes read-only pause/game-over/best-score state for UI rendering.
- Gameplay pauses when Android sends application pause/focus-loss callbacks and resumes only when that system callback had paused an active run. A run already paused by an in-game panel is not automatically resumed.
- These are source changes only; Unity compilation, lifecycle behaviour on physical devices and safe-area rendering remain untested.


## Runner and scenery polish pass (2026-12-25)

- Runner visual now has a subtle torso bounce, head motion and body lean during the run cycle; slide scale remains driven by the existing slide state.
- Daily jacket/shoe cosmetic IDs now map to visible colors, and the park hat cosmetic displays a cap.
- Jump audio manager lookup is retried on demand, covering scene construction order where the runner is created before the audio manager.
- Removed the old fixed city/forest decoration rows and static lane marks from scene generation; the moving scenery recycler is now the single source for those elements, avoiding duplicate scenery.
- Static source review only. Unity C# compilation, generated scene appearance, frame rate and touch/device behaviour still require Unity Editor and Android device testing.


## Game-over HUD correction (2026-12-25)

- Corrected the runtime UI branch ordering so the game-over summary is rendered even though the game-over state also allows a restart.
- The restart button remains available in both the initial menu and game-over state.
- Source change committed; Unity compilation and on-device UI verification remain outstanding.


## Cosmetic store reliability pass (2026-12-25)

- Expire and restore an earlier daily cosmetic trial before granting the next day's trial, preventing stale temporary equipment from becoming the next trial's rollback target.
- Restore a valid previously equipped owned item (or the explicit empty slot) when a trial expires; fall back to the default character for an invalid character slot.
- Crystal earnings now saturate at the integer limit rather than throwing an overflow exception during a run.
- Source changes committed; Unity compilation and device-level store verification remain outstanding.


## Tilt-control sensitivity correction (2026-12-25)

- Fixed the tilt threshold mapping: increasing the sensitivity setting now lowers the required device tilt, while decreasing sensitivity requires a larger tilt.
- Touch and keyboard control paths are unchanged.
- Source change committed; physical-device calibration and play testing remain outstanding.


## Pursuit character animation pass (2026-12-25)

- Added lightweight procedural movement to the guard and dog visuals after a collision: alternating vertical bounce and subtle body rotation.
- Animation reuses existing transforms and creates no per-frame GameObjects or animation clips.
- This is a visual placeholder animation, not a skeletal rig or final character asset. Unity compilation and device performance checks remain outstanding.


## Obstacle visual pass (2026-12-25)

- Added emissive warning bands and side markers to block obstacles.
- Added support feet and a reflective strip to barrier obstacles.
- Decorative pieces have their colliders removed; gameplay collision remains governed by the existing obstacle logic.
- Shared materials are reused to avoid allocating a new material for each obstacle. Unity compilation, visual review, and device performance checks are still pending.


## Staggered obstacle patterns (2026-12-25)

- After the opening 12 seconds, some spawn waves now include a second obstacle in a different lane, staggered 10.5 world units behind the first.
- The pair alternates block/barrier types and reserves the third lane as a route through the pattern; optional crystals can mark that route.
- The pattern is chance-based, preserving single-obstacle waves and avoiding a constant maximum-density sequence. Gameplay balance still needs playtesting in Unity.


## Scenery transform-space correction (2026-12-25)

- Roadside rows and lane marks now advance and recycle entirely through localPosition.
- This avoids mixing world-space movement with local-space recycle thresholds when the scenery root is transformed in a scene.
- Existing spacing, speeds, and recycle distances are unchanged. Unity scene verification remains pending.


## Radio station filtering hardening (2026-12-25)

- Expanded music genre matching for pop, rock, dance, electronic, jazz, hits/top 40, disco, indie, house, techno, soul, funk, blues, reggae, and related music tags.
- Candidate streams are now accepted only when the selected resolved/fallback URL parses as an absolute HTTPS URL, matching the secure-stream search requirement.
- Live endpoint availability, station metadata quality, and playback on Android still require network/device testing.


## Hit feedback pass (2026-12-25)

- The runner now blinks during the existing post-collision invulnerability window, making damage feedback visible without adding particles or per-frame objects.
- Renderer references are cached once after procedural model construction; renderers are restored when the flash ends and when a new run resets the runner.
- Source changes committed. Unity compilation, visual timing, and Android performance still require Editor/device verification.


## Level progression audio cue (2026-12-25)

- Connected the existing procedural level-up sound effect to the level transition event in `NeonGameManager`.
- The cue plays once when score-based progression advances the level; existing environment/theme updates and progress saving remain unchanged.
- Source change committed. Unity compilation and audio playback on Android remain unverified.


## HUD event efficiency pass (2026-12-25)

- The Unity game manager now publishes HUD values only when the displayed integer score, crystal count, or lives actually change, while forcing an initial update when a run starts.
- This removes redundant per-frame UI event dispatches without changing score calculation, gameplay timing, or visible HUD values.
- Source change committed; Unity compilation, profiler measurements, and device performance checks remain outstanding.


## Radio playback URL validation pass (2026-12-25)

- Added a final URL validation immediately before UnityWebRequest audio playback. Even if a station object is passed directly to the public playback method, only absolute HTTPS stream URLs are requested.
- Invalid and non-HTTPS stream addresses are skipped with a visible radio status message; normal HTTPS station discovery and fallback behaviour are unchanged.
- Static source review only. Live station discovery, playback, and Android networking remain untested on device.


## Gameplay object-pooling pass (2026-12-25)

- Added per-kind reuse pools for gems, boots, magnets, blocks, and barriers. Spawned items are reused after collection or passing the player instead of repeatedly creating and destroying their GameObjects.
- Obstacle warning details and shared materials are built once per pooled obstacle instance; pooled transforms are reset before reuse.
- Starting a new run returns active items to their pools, preserving the existing spawn patterns and gameplay rules.
- This is a source-level allocation reduction. Unity profiling, memory bounds under long sessions, collision/gameplay regression tests, and Android device performance checks remain pending.


## Audio settings persistence optimization (2026-12-25)

- Volume slider changes now update the live audio level immediately but debounce disk persistence until the slider has been idle for 0.6 seconds.
- Pending volume changes are flushed when the app pauses, loses focus, quits, or the settings component is disabled.
- Repeated identical sound, vibration, and volume values are ignored to avoid unnecessary preference writes.
- Unity compilation, slider interaction, lifecycle persistence, and Android device tests remain pending.


## Radio playback lifecycle fix (2026-12-25)

- Manual station playback now marks the radio busy for the full stream request, preventing overlapping fetch/playback coroutines.
- Stop now cancels active location lookup, station requests, and stream downloads, resets radio state, clears the clip, and stops location services.
- Disabling the radio component cancels outstanding coroutines and stops audio/location activity.
- HTTPS stream validation remains in place. Network behavior, permission prompts, and audio decoding still require Unity and physical Android testing; this source change does not establish that the reported “Failed to fetch” issue is resolved.


## Scenery initialization lookup optimization (2026-12-25)

- When the game manager is not yet available during scene initialization, the scenery recycler now retries discovery at a two-second interval instead of performing a scene-wide lookup every frame.
- Once found, the manager reference is cached and the existing scenery movement/recycling logic is unchanged.
- Source change only; Unity compilation and profiler/device verification remain pending.


## Crystal wallet persistence optimization (2026-12-25)

- Collecting crystals still updates the wallet and HUD immediately, but repeated pickups now debounce disk persistence for 0.75 seconds rather than forcing a PlayerPrefs.Save on every pickup.
- Pending wallet changes flush on app pause, focus loss, quit, component disable, and before a normal store save, preserving the latest balance across lifecycle and purchase/equip operations.
- Unity compile, long-session persistence, interruption and Android device tests remain pending.


## Tilt control preference persistence optimization (2026-12-25)

- Tilt sensitivity changes continue to affect control immediately, while PlayerPrefs disk persistence is debounced until the slider is idle for 0.6 seconds.
- Pending sensitivity is flushed on pause, focus loss, quit, and component disable. Tiny repeated slider values are ignored.
- Input feel, touch gestures, legacy/new Input System configuration, and Android sensor behavior still require Unity and physical-device validation.


## Runtime HUD event lifecycle fix (2026-12-25)

- The runtime HUD now resolves scene references and subscribes to game HUD/radio status events when enabled, and safely unsubscribes when disabled.
- A subscription guard prevents duplicate handlers when Unity calls both the enable and start lifecycle paths; re-enabling the component restores updates instead of leaving the HUD disconnected.
- Source-level lifecycle fix committed. Unity compilation and an enable/disable play-mode regression test remain pending.

- Follow-up hardening: manager and radio subscriptions are tracked independently, so a component that appears after the HUD's first enable can still be subscribed during the later reference-resolution pass.


## DPI-aware touch gesture threshold (2026-12-25)

- Swipe recognition now uses the configured threshold as a minimum and scales the effective gesture distance using Screen.dpi when the device reports a valid density.
- The DPI-derived threshold is clamped to a conservative 55–120 pixel range; devices without a usable DPI value retain the configured threshold.
- This aims to make lane changes, jump, and slide gestures feel more consistent across different phone pixel densities. Touch feel and device-specific DPI reporting still require physical-device testing.


## Responsive settings panel (2026-12-25)

- The runtime settings panel now sizes and vertically centers itself within the safe-area height rather than using a fixed top offset and fixed card height.
- On short usable screens, control rows compact proportionally to reduce clipping while retaining sound, volume, vibration, control-mode, and tilt-sensitivity options.
- Source braces and class structure were checked after the edit. Unity compilation and layout checks across actual device sizes remain pending.
