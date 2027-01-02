![Save Our SOTS2 Extended](.github/images/title.jpg)

# Save Our SOTS2 Extended

This community patch for **Sword of the Stars II** builds on WILLDIEH's original SOS. It fixes crashes and broken missions, speeds up late-game turns and gives the interface a calmer, more modern look. It's still in beta.

**[Download the latest beta](https://github.com/sjfernandez/Save-Our-SOTS2-Extended/releases)** · [Forum thread](https://forums.kerberos-productions.com/phpBB3/viewtopic.php?t=58002) · [Report a bug](https://github.com/sjfernandez/Save-Our-SOTS2-Extended/issues)

![The full star map screen at turn 100, with dark slate panels, purple systems and a turquoise nebula behind them](.github/images/star-map.jpg)

## Install

**Install this on a clean copy of the game, without other mods.** If you've used mods, uninstall the game in Steam, delete what's left of its folder, then reinstall it. You can install a new beta over an earlier one.

Each release has one `.7z` file. That's the one you need.

1. Open your Sword of the Stars II folder, the one with `bin` and `assets` in it. Back up `bin\x86\sots2_managed.dll` and the `assets` folder.
2. Extract the download into that folder, not into `assets`, and overwrite when asked.
3. Start a game to check that it worked. The panels should be dark slate instead of bright teal, and a mission's title should say "Arrives in 2 turns", not "ETA: 2 Turns".

**Saves from the earlier betas still work.** Saves from a modded game may not load, so start a new game. Saves from the unpatched game haven't been tested, and neither has multiplayer with the new turn code.

On Windows 10 and 11, the game may try to install an old .NET Framework the first time you start it, and fail. You can ignore that. Windows already has a newer one.

On 64-bit Windows you can also run the optional [4 GB patch](#4-gb-patch), which gives the game more memory.

## What's changed

- **[Faster late-game turns](#faster-late-game-turns):** a turn 200 save went from 133 seconds a turn to 12.
- **AI empires can make peace:** they can agree to end a war, or offer you a truce when they're losing or tired of fighting.
- **[New diplomacy screen](#diplomacy-screen):** pick an empire and see its status, actions, history and espionage side by side.
- **Fixed treaties:** weapon limits are enforced, and an AI empire only takes your money if it says yes.
- **[Clearer mission screens](#mission-screens):** see when your fleet arrives, and order extra ships before you send it.
- **Fixed missions:** evacuations bring people home, even after a recall or a retreat. Interdict missions stop an enemy's trade station from exporting.
- **Calmer look:** dark slate panels, softer empire colors, and a star map with clearer icons and a new nebula sky.
- **Better 3D picture:** ships have softer shadows, engine flames keep their color, and edges are smoother with antialiasing on.
- **[Readable on big screens](#interface-size):** text and buttons no longer shrink above 1080p.
- **[Battle speed dial](#battle-speed-dial):** pause or speed up a battle with the mouse, up to 100x.
- **Fewer crashes:** fixes include damaged autosaves, the Von Neumann, and Tempest Arrays hitting a Suul'ka's reflect shield.
- **Earlier work:** WILLDIEH reworked how the AI handles budgets, colonies and fleets, and Rossinna turned AI trade back on.

The [release notes](https://github.com/sjfernandez/Save-Our-SOTS2-Extended/releases) have the full list of changes.

## Faster late-game turns

**Late-game turns are about 11 times faster** in v2.0.0-beta8. On a turn 200 save, ending a turn used to take over 2 minutes. Now it takes 12 seconds.

```text
Seconds to end a turn, turn 200

Before  ██████████████████████████████████████  133
Now     ███  12
```

Most of the wait was wasted work. For every colony fleet and every planet it considered, the AI simulated up to 500 turns of colony growth, then threw the answer away. To check one ship's damage, the game read the sections of every other ship too. Now it skips all that.

"Before" is v2.0.0-beta4, the last version without any speed work. The times are averaged over 3 turns of the same save on one PC. It had 8 AI empires, 3 of them Loa, and about 6,000 ships. Your times will be different.

## Mission screens

Since v2.0.0-beta6, the mission title tells you when the fleet will arrive. Up to three short lists show the details, including travel time and shipbuilding costs. Hover over a line to see what it means.

![The whole colonize screen. The title says the fleet arrives in 2 turns, and the lists are at the top right.](.github/images/mission-screen.jpg)

Here are the lists up close:

![Three lists: mission time, how long the colony takes to develop, and the build time and cost of the extra ship](.github/images/mission-lists.jpg)

In this example, the fleet waits one turn for an extra colonizer. The colony is fully developed after 98 turns.

Use the up and down arrows next to a ship in the fleet list to choose how many extra ships to order. The order goes through when you confirm the mission. You can check or cancel it in the build queue. Loa fleets still choose their ships after you confirm.

## Diplomacy screen

Since v2.0.0-beta12, every empire you've met is in one list. Pick one to see its status, actions, history and espionage side by side. They used to be behind small arrows on each card.

![The diplomacy screen, with 5 empires in a list on the left and 4 cards about the chosen one](.github/images/diplomacy.jpg)

Each empire's color runs along the top of its cards, so you can tell two empires of the same race apart. The cards also show how many points you can spend on that empire.

## Interface size

Since v2.0.0-beta4, text and buttons on screens above 1080p appear the size they'd be at 1080p. The 3D view stays at full resolution. The game enlarges the original font images, so text looks a little softer. At 1080p and below, nothing changes by default.

To adjust the size, open `bin\x86\uiscale.ini` in Notepad. Change `Height`, save the file and restart the game.

| Height | What you'll see |
| --- | --- |
| `900` | A slightly larger interface |
| `1200` | A slightly smaller interface |
| `0` | Scaling off |

I've played it at 1440p in a borderless window. It hasn't been tried on a 4K screen or in real fullscreen yet, so if you do, please [tell me how it goes](https://forums.kerberos-productions.com/phpBB3/viewtopic.php?t=58002).

It works through a small helper, `bin\x86\X3DAudio1_7.dll`, that sits beside `mars.exe` and never edits it. Keep it even if you turn scaling off, because the better 3D picture and a crash fix are in there too.

## Battle speed dial

Since v2.0.0-beta4, there's a speed dial under the battle clock. Click the middle to pause or resume. The dial shows the current speed even when you're paused.

The arrows change the speed in steps of 1x or 4x. Click **Max** for 100x or **1x** for normal speed. The keyboard shortcuts still work. Hover over a button to see its shortcut.

The dial stays hidden when you fight another human player because the game doesn't allow speed changes in those battles.

## 4 GB patch

On 64-bit Windows, this optional script lets the 32-bit game use 4 GB of memory instead of 2 GB. Read `SOS 4GB Patch/README.txt` before you run it.

The script sets the Large Address Aware flag in your own `bin\x86\mars.exe`. It edits that file in place. The download doesn't include a copy of the executable.

## Contributing

Bug reports and pull requests are welcome. [CONTRIBUTING.md](.github/CONTRIBUTING.md) explains how to report a bug, build the code and send a change.

The interface scaling source is in `tools/uiscale/`. To build the helper and its test program, run `build.sh` from Git Bash with LLVM and the Windows 10 SDK installed.

## Picture credits

The galaxy is NGC 1300. Photo: NASA, ESA, and The Hubble Heritage Team (STScI/AURA). The ship badges in the title picture are from the game, by Kerberos Productions.
