# UnityExplorer Installer

Tiny WinForms app that installs / uninstalls BepInEx + [UnityExplorer](https://github.com/sinai-dev/UnityExplorer) into a Unity game.

Pick the game's .exe and it detects whether it's Unity, Mono or IL2CPP, and x86 or x64. Then press Install or Uninstall.

## What you need

### To just use it
- Windows 10/11 (64-bit)
- Download `UnityExplorerInstaller.exe` from the [Releases](../../releases) page.

That's it. The exe is self-contained, so you don't need to install .NET or anything else. BepInEx and UnityExplorer are bundled inside it, so no internet connection is needed either.

### To build it yourself
- Windows
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Internet access on the first build (the zips below are downloaded once into `BepInEx_data/`)

```
dotnet publish -c Release -o publish
```

The exe ends up in `publish/`.

## Dependencies (bundled in the exe)

| What | Version | Used for |
| --- | --- | --- |
| [BepInEx](https://github.com/BepInEx/BepInEx) | 5.4.23.6 (win x64 / x86) | Mono games |
| [BepInEx](https://github.com/BepInEx/BepInEx) | 6.0.0-pre.2, Unity.IL2CPP (win x64 / x86) | IL2CPP games |
| [UnityExplorer](https://github.com/sinai-dev/UnityExplorer) | 4.9.0, BepInEx5.Mono | Mono games |
| [UnityExplorer](https://github.com/sinai-dev/UnityExplorer) | 4.9.0, BepInEx.IL2CPP | IL2CPP games |

The BepInEx 6 pre.2 build is old, so very new Unity versions may not work with it.

## Notes
- Uninstall deletes the whole `BepInEx` folder in the game directory, including configs and any other plugins.
- Windows only, and only for Unity games.
