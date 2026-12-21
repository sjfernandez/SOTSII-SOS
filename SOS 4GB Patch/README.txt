SOS 4GB Patch
=============

Sword of the Stars II is a 32-bit game, so Windows caps it at 2 GB of memory.
Long games can hit that ceiling and crash, usually somewhere past turn 150 to
200. This patch sets one flag in your own mars.exe ("Large Address Aware") so
64-bit Windows gives the game 4 GB instead. Lots of old 32-bit games get the
same fix.

It doesn't ship a mars.exe. It changes the one already in your install (2
bytes: the flag and the header checksum) and makes a backup first.


How to use it
-------------

1. Quit the game.
2. Put this "SOS 4GB Patch" folder in your Sword of the Stars II folder (the
   one with bin and assets in it). Extracting the SOS archive there already
   does that.
3. Double-click "SOS 4GB Patch.bat".

If it says Windows won't let it change mars.exe, right-click the .bat and
choose "Run as administrator".

You need 64-bit Windows to get anything out of it. On 32-bit Windows the flag
does nothing.


Undo
----

Double-click "SOS 4GB Patch - Undo.bat". That gives you back the original
mars.exe byte for byte. There's also a copy of the original next to it, called
mars.exe.before-4gb-patch.

Steam's "Verify integrity of game files" puts the original back too.


Good to know
------------

- Steam replaces mars.exe whenever it updates the game or verifies its files.
  Run the patch again afterwards.
- It only patches the Steam version of mars.exe it knows (2.0.25104.1). Any
  other file gets left alone. If you have a different version and you're sure
  it's the game's mars.exe, run it from PowerShell with -Force:
    powershell -ExecutionPolicy Bypass -File "SOS 4GB Patch.ps1" -Force
- The .bat just runs "SOS 4GB Patch.ps1". It's plain text, so open it in
  Notepad if you want to see what it does before running it.
