Modified version of the **OnlyTame** mod by [llunak](https://github.com/llunak).

## Main changes:
- classic checkbox replaced with button
- added buildings (Apothecary, Critter Pick Up)
- added the ability for localization
- includes Russian localization

## For Local Downloads:

A local compiled copy of this mod is available in the [Releases](https://github.com/Tollifer/oni-onlytame/releases) section.

This mod should be installed into the `local` folder.
* Windows: `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local`
* Mac OS: `/Users/(your_user_name)/Library/Application Support/unity.Klei.Oxygen Not Included/mods/Local`
* Linux: `~/.config/unity3d/Klei/Oxygen Not Included/mods/Local`

## For Compiling this repository

**Before compiling**, change the path for `GameManaged` in `OnlyTame.csproj` to where you have the game installed. Or specify your own path directly when building by CLI.

*For example:*`dotnet build -p:GameManaged=G:\OxygenNotIncluded\OxygenNotIncluded_Data\Managed`

**After compiling**, the Mod will automatically go to the local mods folder according to your OS (the corresponding paths is indicated above). If you need to send the mod somewhere else, you can use `-p:InstallFolder=/some/path`
