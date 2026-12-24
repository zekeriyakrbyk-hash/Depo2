# Neon Sprint — Native Unity Project

Neon Sprint is being migrated to a native Unity Android game. The active runtime on this branch is C# and Unity: no browser game loop, Three.js, Vite, npm package runtime, or Capacitor wrapper is used.

## Unity version

- Unity Editor: **6000.0.0f1** (Unity 6.0)
- Project root: repository root
- Main scene: `Assets/Scenes/Main.unity`
- Android package ID to configure in Player Settings: `com.neonsprint.threed`

## Create the main scene

1. Open the repository root as a Unity project in Unity Hub.
2. Wait for Unity to import the Assets and Packages folders.
3. From the Unity menu choose **Tools → Neon Sprint → Create Native Unity Scene**.
4. Open `Assets/Scenes/Main.unity` and press Play.
5. Test lane movement, jump, slide, obstacle collision, pickups, camera follow, and performance in Play Mode before making an Android build.

The scene builder creates the camera, directional light, ambient/fog settings, runner Rigidbody/CapsuleCollider, game controller, and procedural city/road environment.

## Native runtime architecture

- `NativeRunnerMotor.cs`: Rigidbody-based player motion, lane changes, jump, slide, grounding and collision callbacks.
- `NativeRunnerWorld.cs`: Unity road, buildings, facade textures, street lights, obstacle and crystal spawning; moving objects advance toward the player in the negative Z direction during FixedUpdate.
- `NativeRunnerCamera.cs`: third-person follow camera.
- `NativeRunnerGame.cs`: run state, score, lives and crystal collection.
- `NativeRunnerInput.cs`: keyboard and mobile swipe/touch controls.
- `NativeRunnerSceneBuilder.cs`: reproducible Unity scene setup.

## Android release status

This branch is a Unity project source migration, not a verified release build. An Android AAB has **not** been built or device-tested from this branch. Configure Android Build Support and the Android SDK/NDK through Unity Hub, then set the application identifier and signing settings in Unity Player Settings.

The former upload keystore is retained at `android/app/NeonRun.jks` as a backup only; the old Capacitor/Gradle application wrapper has been removed. Do not delete or replace that key unless its backup and Play App Signing relationship have been verified. A Unity-generated Android build must be configured to use the same upload key before it can update an existing Play Console listing.

## Preserved project information

- `privacy-policy.html` is retained.
- Unity package manifest and project settings are retained.
- Existing shop, radio, audio, notification and monetization scripts are still in the repository as migration material. They are not yet proven to be connected to the new native gameplay scene. Do not claim AdMob, in-app purchases, radio or notifications are release-ready until their native Unity integrations are implemented and tested.
