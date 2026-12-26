# Neon Sprint 3D - Startup Scene

This folder contains the Unity startup scene.

The Unity Editor creates `Main.unity` automatically when the project finishes importing scripts, using:

- `Assets/Editor/NeonSceneSetup.cs`
- `Assets/Editor/NeonUnityBuildGuard.cs`

The generated scene contains the main camera, runner, game manager, track, menu, audio, radio, notification, and monetization components.

Do not create a second startup scene or remove existing build scenes. The build guard adds `Assets/Scenes/Main.unity` to Build Settings while preserving other enabled scenes.

After opening the project, wait for script compilation and asset import to finish. Then confirm that `Main.unity` exists and is enabled in File > Build Settings before building.
