# UnityExplorer Installer

Tiny WinForms app that installs / uninstalls BepInEx + [UnityExplorer](https://github.com/sinai-dev/UnityExplorer) into a Unity game.

Pick the game's .exe and it detects whether it's Unity, Mono or IL2CPP, and x86 or x64. Then press Install or Uninstall.

## Build

    dotnet publish -c Release -o publish

The BepInEx and UnityExplorer zips are downloaded into `BepInEx_data/` on the first build and embedded in the exe, so the result is one standalone file.
