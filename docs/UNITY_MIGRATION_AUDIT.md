# Depo2 Unity migration status

## Runtime target

The game source in this branch is Unity 6 / C#. The old Three.js/Vite runtime, web entry point, npm dependency manifests and JavaScript gameplay modules are removed from this Unity-only branch.

## Preserved Android identity and signing material

- Application ID: `com.neonsprint.threed`.
- Existing upload keystore: `android/app/NeonRun.jks` (retained at its original path).
- Existing Gradle signing reference: `android/app/build.gradle` (retained unchanged).
- Local signing values belong in the ignored `android/key.properties` file and are imported by `NeonAndroidSigningBridge` into Unity Player Settings. No passwords are committed or logged.
- Unity Android manifest overlay remains under `Assets/Plugins/Android/AndroidManifest.xml`.

The old Capacitor launcher and web runtime are not used as the Unity game runtime. The retained Android signing files are migration references only; Unity generates the Android player from the Unity project.

## Unity systems carried into this branch

Core runner, input, curved/variable-width track, five stage environments, obstacle and pickup spawning, stage progression, cosmetics/store UI, audio and dynamic music, radio manager, daily challenges, optional notifications, monetization bridge, runtime diagnostics, scene generator and Android build guard.

## Known limits

Some systems remain prototypes or provider interfaces. AdMob, Google Play Billing/RevenueCat, radio stream reliability, location permission handling and notification delivery need real provider setup and Android device testing. The scene is generated from the Editor setup tool; it is not a checked-in authored scene asset.

## Validation

No Unity Editor compilation, Play Mode session, Android device test, FPS/memory test or signed AAB verification has been run in this environment. Do not treat this branch as a verified release build.
