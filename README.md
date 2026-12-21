# Save Our SOTS2
Thread on Kerberos forums: https://forums.kerberos-productions.com/phpBB3/viewtopic.php?t=58002

To collaborators: please avoid committing directly into **"master"**, when possible.

## 4 GB patch

`SOS 4GB Patch/` has a script that sets the Large Address Aware flag on the player's own `bin\x86\mars.exe`, so the 32-bit game can use 4 GB of memory instead of 2 GB on 64-bit Windows. It patches the file in place and never ships a copy of `mars.exe`. See `SOS 4GB Patch/README.txt`.
