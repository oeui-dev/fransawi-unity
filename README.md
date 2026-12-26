# fransawi-unity

The fransawi street world as a Unity project, built for Android in GitHub Actions.

- No Unity Editor is opened by hand. `Assets/Editor/AndroidBuild.cs` creates the scene and the
  player settings, then builds the APK, so the repo is code plus an editor script.
- `Assets/Scripts/WorldBootstrap.cs` assembles the street at runtime from primitives.
- Build output: `build/Android/fransawi.apk`, uploaded as the `fransawi-apk` workflow artifact.

Unity version: 6000.0.87f1 (pinned in `ProjectSettings/ProjectVersion.txt`).
