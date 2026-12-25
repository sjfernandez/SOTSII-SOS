# Save Our SOTS2
Thread on Kerberos forums: https://forums.kerberos-productions.com/phpBB3/viewtopic.php?t=58002

To collaborators: please avoid committing directly into **"master"**, when possible.

## Faster late-game turns

**Late-game turns are about 3 times faster** in v2.0.0-beta5 and later. On the same turn 200 save, ending a turn went from 134 seconds to 41. The download is on the [releases page](https://github.com/sjfernandez/SOTSII-SOS/releases).

```text
Seconds to end a turn, turn 200

Before  ██████████████████████████████████████  134
After   ████████████  41
```

| Seconds per turn | Before | After |
| --- | ---: | ---: |
| **Whole turn** | **134** | **41** |
| AI planning | 93 | 24 |
| Battles, end of turn | 30 | 11 |
| Fleet movement | 11 | 6 |

For every colony fleet and every planet it considered, the AI simulated up to 500 turns of colony growth, then threw the answer away. Now it skips that. The game also remembers things it kept asking its database for, such as where each fleet is going.

The test game had 8 AI empires (3 of them Loa), and the times are averaged over 2 turns on one PC. Yours will be different. Loa empires gained the most. The new turn code hasn't been tried in multiplayer yet.

## Interface size

**The interface is readable on screens bigger than 1080p** in v2.0.0-beta4 and later. The game draws its text and buttons at a fixed size, so on a 1440p or 4K screen they shrink. Now they're the size they'd be at 1080p, and the 3D still runs at full resolution. At 1080p and below, nothing changes.

Want it bigger or smaller? Open `bin\x86\uiscale.ini` in Notepad, change `Height` and restart the game. 1200 is a bit smaller, 900 is a bit bigger and 0 turns it off. Text is slightly softer than before, because the game's fonts are pictures that now get enlarged.

I've played it at 1440p in a borderless window. It hasn't been tried on a 4K screen or in real fullscreen yet, so if you do, tell me how it goes.

It works through a small helper, `bin\x86\X3DAudio1_7.dll`, that sits beside `mars.exe` and never edits it. Delete the DLL to remove the feature. The source is in `tools/uiscale/`. `build.sh` builds it and its test program from Git Bash with LLVM and the Windows 10 SDK.

## Battle speed dial

The game has always had keys to speed up a battle, but nothing on screen mentioned them. Since v2.0.0-beta4 there's a dial under the battle clock. Click the middle to pause or play. It shows the current speed, even while you're paused.

The arrows change the speed by 1x or 4x. "Max" jumps to 100x, and "1x" takes you back to normal. The keys still work, and if you hover over a button it tells you which key does the same thing.

The dial is hidden when you're fighting another human player, because the game doesn't allow speed changes there.

## 4 GB patch

`SOS 4GB Patch/` has a script that sets the Large Address Aware flag on the player's own `bin\x86\mars.exe`, so the 32-bit game can use 4 GB of memory instead of 2 GB on 64-bit Windows. It patches the file in place and never ships a copy of `mars.exe`. See `SOS 4GB Patch/README.txt`.
