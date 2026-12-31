# SOS 4GB Patch
#
# Lets Sword of the Stars II use up to 4 GB of memory instead of 2 GB on 64-bit
# Windows, by setting the "Large Address Aware" flag in the header of your own
# bin\x86\mars.exe. Changes 2 bytes: the flag and the header checksum.
#
# Usage (or just double-click "SOS 4GB Patch.bat"):
#   powershell -ExecutionPolicy Bypass -File "SOS 4GB Patch.ps1" [-Path <mars.exe>] [-Undo] [-Force]
#
#   -Path   mars.exe to patch. Default: bin\x86\mars.exe in the game folder this
#           script was extracted into.
#   -Undo   Clear the flag again (gives back the original file byte for byte).
#   -Force  Patch a mars.exe this script doesn't recognise (another version).
#
# Steam puts the original mars.exe back when it updates the game or verifies
# its files. Run this again afterwards.

param(
    [string]$Path,
    [switch]$Undo,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'

# mars.exe versions this script knows, by SHA-256.
$KnownOriginal = @{
    '00bf12a3846ce5ee0256b4bf15a756356a634fd44725d8d6a05d54b3858c9838' = 'Steam, version 2.0.25104.1'
}
$KnownPatched = @{
    '5f34f88d0ca3432cdc6aba6348792283d746a081786b90036b225ef80266cc9d' = 'Steam, version 2.0.25104.1'
}

$LargeAddressAware = 0x0020

Add-Type -TypeDefinition @'
public static class SosPeChecksum
{
    // Same algorithm as Windows' CheckSumMappedFile and editbin.
    public static uint Compute(byte[] data, int checksumOffset)
    {
        ulong sum = 0;
        int length = data.Length;
        for (int i = 0; i < length; i += 2)
        {
            if (i == checksumOffset || i == checksumOffset + 2)
                continue;
            uint word = data[i];
            if (i + 1 < length)
                word |= (uint)data[i + 1] << 8;
            sum += word;
            sum = (sum & 0xFFFF) + (sum >> 16);
        }
        sum = (sum & 0xFFFF) + (sum >> 16);
        return (uint)(sum + (ulong)length);
    }
}
'@

function Write-Done([string]$message) { Write-Host $message -ForegroundColor Green }
function Stop-WithError([string]$message) { Write-Host $message -ForegroundColor Red; exit 1 }

function Get-Sha256([byte[]]$data) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return ([System.BitConverter]::ToString($sha.ComputeHash($data))).Replace('-', '').ToLowerInvariant() }
    finally { $sha.Clear() }
}

function Get-UInt16([byte[]]$d, [int]$o) { return [int][System.BitConverter]::ToUInt16($d, $o) }
function Get-Int32([byte[]]$d, [int]$o) { return [System.BitConverter]::ToInt32($d, $o) }

# --- Find mars.exe ----------------------------------------------------------

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $Path) {
    $candidates = @(
        (Join-Path $here '..\bin\x86\mars.exe'),
        (Join-Path $here 'bin\x86\mars.exe'),
        (Join-Path $here 'mars.exe')
    )
    foreach ($c in $candidates) {
        if (Test-Path -LiteralPath $c -PathType Leaf) { $Path = $c; break }
    }
    if (-not $Path) {
        Stop-WithError ("Couldn't find bin\x86\mars.exe.`n" +
            "Put the 'SOS 4GB Patch' folder in your Sword of the Stars II folder (the one with bin and assets in it),`n" +
            "or run the script with -Path ""<path to mars.exe>"".")
    }
}
if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { Stop-WithError "File not found: $Path" }
$Path = (Resolve-Path -LiteralPath $Path).ProviderPath
Write-Host "mars.exe: $Path"

# --- Make sure we can write to it ---------------------------------------------

try {
    $probe = [System.IO.File]::Open($Path, 'Open', 'ReadWrite', 'None')
    $probe.Close()
}
catch [System.UnauthorizedAccessException] {
    Stop-WithError ("Windows won't let this script change mars.exe. Right-click 'SOS 4GB Patch.bat' and choose 'Run as administrator'.`n" +
        "If that doesn't help, right-click mars.exe, choose Properties and untick Read-only.")
}
catch [System.IO.IOException] {
    Stop-WithError "mars.exe is in use. Quit Sword of the Stars II and try again."
}

# --- Read and check the file --------------------------------------------------

$bytes = [System.IO.File]::ReadAllBytes($Path)
$hash = Get-Sha256 $bytes

if ($bytes.Length -lt 0x400 -or $bytes[0] -ne 0x4D -or $bytes[1] -ne 0x5A) { Stop-WithError "This isn't a Windows program (no MZ header). Nothing changed." }
$pe = Get-Int32 $bytes 0x3C
if ($pe -lt 0x40 -or $pe + 0x60 -gt $bytes.Length -or
    $bytes[$pe] -ne 0x50 -or $bytes[$pe + 1] -ne 0x45 -or $bytes[$pe + 2] -ne 0 -or $bytes[$pe + 3] -ne 0) {
    Stop-WithError "This isn't a Windows program (no PE header). Nothing changed."
}
$machine = Get-UInt16 $bytes ($pe + 4)
$characteristicsOffset = $pe + 22
$optionalMagic = Get-UInt16 $bytes ($pe + 24)
$checksumOffset = $pe + 24 + 64
if ($machine -ne 0x14C -or $optionalMagic -ne 0x10B) {
    Stop-WithError "This isn't a 32-bit x86 program, so the 4 GB patch doesn't apply. Nothing changed."
}
$characteristics = Get-UInt16 $bytes $characteristicsOffset
$isPatched = ($characteristics -band $LargeAddressAware) -ne 0

if ($KnownOriginal.ContainsKey($hash)) { Write-Host "Recognised: original mars.exe ($($KnownOriginal[$hash]))." }
elseif ($KnownPatched.ContainsKey($hash)) { Write-Host "Recognised: 4 GB patched mars.exe ($($KnownPatched[$hash]))." }
else {
    Write-Host "This mars.exe isn't one this script knows (SHA-256 $hash)." -ForegroundColor Yellow
    if (-not $Force) {
        Stop-WithError ("Nothing changed. It's probably a different game version. If you're sure it's Sword of the Stars II's mars.exe,`n" +
            "run the script again with -Force.")
    }
    Write-Host "-Force given, carrying on." -ForegroundColor Yellow
}

# --- Patch or undo ------------------------------------------------------------

if ($Undo) {
    if (-not $isPatched) { Write-Done "mars.exe doesn't have the 4 GB patch. Nothing to undo."; exit 0 }
    $newCharacteristics = $characteristics -band (-bnot $LargeAddressAware) -band 0xFFFF
}
else {
    if ($isPatched) { Write-Done "mars.exe already has the 4 GB patch. Nothing to do."; exit 0 }
    $newCharacteristics = $characteristics -bor $LargeAddressAware
}

if (-not $Undo) {
    $backup = "$Path.before-4gb-patch"
    if (-not (Test-Path -LiteralPath $backup)) {
        [System.IO.File]::WriteAllBytes($backup, $bytes)
        Write-Host "Backed up the original to: $backup"
    }
}

[System.BitConverter]::GetBytes([uint16]$newCharacteristics).CopyTo($bytes, $characteristicsOffset)
$checksum = [SosPeChecksum]::Compute($bytes, $checksumOffset)
[System.BitConverter]::GetBytes($checksum).CopyTo($bytes, $checksumOffset)

# Write a temp copy first, then swap it in, so a failed write can't leave half a file.
$temp = "$Path.4gb-patch-tmp"
[System.IO.File]::WriteAllBytes($temp, $bytes)
$check = [System.IO.File]::ReadAllBytes($temp)
if ((Get-Sha256 $check) -ne (Get-Sha256 $bytes)) {
    Remove-Item -LiteralPath $temp -Force
    Stop-WithError "Writing the new mars.exe failed. Nothing changed."
}
[System.IO.File]::Copy($temp, $Path, $true)
Remove-Item -LiteralPath $temp -Force

$newHash = Get-Sha256 ([System.IO.File]::ReadAllBytes($Path))
if ($Undo) {
    Write-Done "Done. The 4 GB patch is removed."
    if ($KnownOriginal.ContainsKey($newHash)) { Write-Host "mars.exe matches the original file again." }
}
else {
    Write-Done "Done. mars.exe can now use up to 4 GB of memory."
    if ($KnownPatched.ContainsKey($newHash)) { Write-Host "mars.exe matches the known good patched file." }
    Write-Host "Steam puts the original back when it updates the game or verifies its files. Run this again if that happens."
}
exit 0
