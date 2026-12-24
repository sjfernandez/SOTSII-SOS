# Save Our SOTS2
Thread on Kerberos forums: https://forums.kerberos-productions.com/phpBB3/viewtopic.php?t=58002

To collaborators: please avoid committing directly into **"master"**, when possible.

## 4 GB patch

`SOS 4GB Patch/` has a script that sets the Large Address Aware flag on the player's own `bin\x86\mars.exe`, so the 32-bit game can use 4 GB of memory instead of 2 GB on 64-bit Windows. It patches the file in place and never ships a copy of `mars.exe`. See `SOS 4GB Patch/README.txt`.

## Interface size

On screens taller than 1080 pixels, the interface is drawn the size it would be at 1080p, and the 3D stays at full resolution. Change `Height` in `bin\x86\uiscale.ini` to adjust it, or set it to 0 to turn it off.

It works through a small helper, `bin\x86\X3DAudio1_7.dll`, that sits beside `mars.exe` and never edits it. Delete the DLL to remove the feature. The source is in `tools/uiscale/`. `build.sh` builds it and its test program from Git Bash with LLVM and the Windows 10 SDK.
