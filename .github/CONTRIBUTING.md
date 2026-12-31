# Contributing

Thanks for wanting to help. You don't need to write code: a clear bug report is worth a lot here.

## Report a bug

Open an [issue](https://github.com/sjfernandez/Save-Our-SOTS2-Extended/issues/new/choose) and pick the bug report. It asks for:

- which version you're on, for example v2.0.0-beta14
- what happened and what you expected
- how to make it happen again
- your race, and whether it was single player or multiplayer
- whether you've used other mods, in this install or in that save

This project is meant for a clean copy of the game. If you've used other mods, check that the bug still happens on a clean install, in a new game. The [install steps](../README.md#install) say how.

Attach a zip with the newest log from `%LOCALAPPDATA%\Sword of the Stars II\log` and a save from just before the problem. Issues are public and logs contain your Windows username, so replace it first if you'd rather keep it private.

Just have a question? Ask in [Discussions](https://github.com/sjfernandez/Save-Our-SOTS2-Extended/discussions).

## Suggest a change

This mod stays close to the original game. We fix what's clearly broken and finish what Kerberos clearly started, so current players don't have to relearn anything. Exploits count as broken. New systems and big rebalances don't fit here, even good ones.

Tell us why you think your idea suits the base game.

Before you spend time on it, check where your change fits:

| | What |
|---|---|
| **Send a pull request** | Bug fixes, typos and text, guides, speed fixes with timings |
| **Ask in an issue first** | Game balance, new features, new art, anything big, anything that changes what's stored in a save |
| **Not for this project** | Built `.dll` or `.exe` files, other mods merged in, new game systems, clean-ups across the whole code |

Changes to game balance need a yes in the issue, even when the old numbers look wrong. Loa play differently from every other race, and that has to stay.

## Send a change

Nobody pushes straight to `master`. Every change comes in as a pull request, and the owner decides what gets merged.

1. Fork this repository. That gives you your own copy on GitHub.
2. Make a branch in your fork, with one topic per branch.
3. Make the change, build it and try it in the game.
4. Open a pull request. This project is itself a fork, so check the top of the page: the base repository should be `sjfernandez/Save-Our-SOTS2-Extended` and the base branch `master`.

Say what you changed, why, and what you tested. Tell us what you didn't test too, because that's where we'll look first.

We read every change before we run it. We may ask for fixes or say no, and it helps if the pull request is small. To update it, push to the same branch.

## Build the game code

The code in `Kerberos/` builds to `sots2_managed.dll`. You need Windows and Visual Studio 2022, or its Build Tools, with .NET desktop support.

Visual Studio 2022 doesn't include the files for .NET Framework 4.0, so get those first:

1. Download [Microsoft.NETFramework.ReferenceAssemblies.net40](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net40) from NuGet.
2. Rename the `.nupkg` file to `.zip` and extract it, for example to `C:\net40`.

Then open Developer PowerShell for VS 2022 in your copy of the project and run:

```powershell
msbuild sots2_managed.csproj /t:Rebuild /p:Configuration=Release /p:DebugType=none /p:TargetFrameworkRootPath=C:\net40\build\
```

The build ends with 5 errors about copying `.nlp` files. Ignore those. Any other error is real. About 43 warnings is normal. Your DLL is `obj\Release\sots2_managed.dll`.

The interface scaling helper is separate. Its source is in `tools/uiscale/`.

## Try it in the game

1. Install the [latest release](https://github.com/sjfernandez/Save-Our-SOTS2-Extended/releases) first, on a clean copy of the game.
2. Close the game and its launcher.
3. Back up `bin\x86\sots2_managed.dll` and the `assets` folder in your game folder.
4. Copy your DLL into `bin\x86`, and the project's `assets` folder over the game's.

Test on a copy of your save.

## Before you open the pull request

- Keep the line endings and encoding of the files you edit, or the whole file shows up as changed.
- Don't reformat or rename code you aren't fixing.
- Old saves have to keep loading.
- Don't add `mars.exe`, built DLLs, logs or saves.
- Add a line under "Unreleased" in [CHANGELOG.md](../CHANGELOG.md) if players will notice the change.
- Commits show your name and email to everyone. GitHub can give you a [private address](https://docs.github.com/en/account-and-profile/setting-up-and-managing-your-personal-account-on-github/managing-email-preferences/setting-your-commit-email-address) for that.

[AGENTS.md](../AGENTS.md) has more about the code and the traps in it. If you use an AI tool, have it read that file first, and check its work yourself before you send it.
