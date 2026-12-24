# Depo2 Unity port – implementation status

Working branch: `unity/complete-feature-port`  
Reference branch: `main` (kept unchanged)

## Source inventory checked

The repository contains both the original Three.js/Capacitor implementation and a partial Unity project. The original game source is not limited to `android/app`:

- `src/main.js` and root `main.js`: Three.js scene, environment, runner loop, HUD, obstacles, collectible logic, radio/location, settings, and game UI.
- `src/store.js`: cosmetic catalog, wallet, owned/equipped state, daily outfit trial, appearance settings, and crystal-pack UI.
- `src/admob.js`: consent initialization, interstitial placements, and rewarded continue callbacks.
- `src/purchases.js`: RevenueCat product lookup and purchase receipt handling.
- `src/diagnostics.js`: browser-side diagnostics.
- `android/app/**`: Capacitor Android host, manifest, resources, Java application classes, Gradle configuration, and a tracked keystore.
- `Assets/Scripts/**`: existing Unity gameplay, store, radio, settings, diagnostics and runner scripts.
- `Assets/Editor/**`: editor-time scene and visual setup scripts.

## Work committed to this branch

- Added slide action and downward swipe/down-key input to the runner.
- Added low-barrier collision handling that respects the slide state.
- Exposed game HUD state to runtime UI.
- Added `NeonRuntimeUI.cs` for home, gameplay HUD, pause/game-over, store, character appearance, radio and settings screens.
- Wired the runtime UI, radio manager and audio settings into `NeonSceneSetup.cs`.
- Expanded radio genre filtering to include pop, rock, dance, electronic, jazz, hits and top 40 tags, while requiring a usable stream URL.
- Added `NeonMonetizationGateway.cs` as a safe SDK boundary. It deliberately does not simulate ads, purchases or rewards.

## Feature parity still not proven

| Original feature | Unity port status |
|---|---|
| Three-lane runner, jump and slide | C# logic present; Unity runtime test pending |
| Level progression and speed ramp | Partial C# logic present; source parity and tests pending |
| Original 3D scene, city art and animation quality | Not fully ported; current scene builder uses generated primitives |
| Crystal wallet and cosmetic ownership | Partial C# store present; full parity and persistence migration tests pending |
| Daily outfit claim/trial | C# logic present; visual mapping and date-boundary tests pending |
| Radio nearby/city lookup | C# Radio Browser client present; device permission, stream compatibility and live tests pending |
| AdMob consent/interstitial/rewarded | Not integrated; provider SDK, app IDs, ad-unit IDs and callbacks required |
| RevenueCat/Google Play purchases | Not integrated; Unity SDK, production key, product setup and receipt verification required |
| Android launcher / AAB | Not converted to Unity runtime; Unity Android export and signed AAB build pending |
| Device compatibility / performance | Not tested on a physical device |

## Safety and preservation rules

- Do not merge this branch into `main` until Unity Editor compilation, scene-open, Android build, signing, and physical-device tests pass.
- Do not delete the Three.js/Capacitor source while it remains the only verified runnable release.
- Do not move, overwrite, print, or commit new signing secrets. The tracked `android/app/NeonRun.jks` is a security concern if the repository is public; keep the repository private and handle any upload-key reset through Play Console separately.
- The app ID to preserve is `com.neonsprint.threed`.
- A Unity C# source commit is not proof of a working Unity Android app. The project has not been compiled by Unity Editor in this workflow.

## Next required engineering steps

1. Port the full scene/environment and obstacle/collectible patterns from the original Three.js source, rather than relying on placeholder primitives.
2. Compare every `src/store.js` cosmetic, daily reward and persistence rule against `NeonCosmeticStore.cs`; migrate existing local save data safely.
3. Add and configure the supported Unity AdMob and RevenueCat/Unity IAP SDKs, then test consent, rewarded callbacks, interstitial placements, product IDs and verified receipts.
4. Configure Unity Android player settings, permissions, ABI, Gradle export and signing without exposing credentials.
5. Open the project in Unity Editor, generate/save the scene, compile, create a signed AAB and test on the user's Android device.
