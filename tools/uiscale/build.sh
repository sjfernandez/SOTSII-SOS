#!/bin/sh
# Builds the helper and its two tests with LLVM and the Windows SDK. Usage: build.sh <output folder>
set -e
export MSYS2_ARG_CONV_EXCL='*'
L="/c/Program Files/LLVM/bin"; cd "$(dirname "$0")"; V=10.0.26100.0; K="C:/Program Files (x86)/Windows Kits/10"; O="$1"
CF="--target=i686-pc-windows-msvc -O2 -std=c11 -fno-builtin -fasm-blocks -fms-extensions -Wall -Wno-builtin-requires-header -Wno-incompatible-library-redeclaration -Wno-pragma-pack -Wno-unknown-pragmas -Wno-ignored-attributes"
for e in Edges Weights Blend; do "/c/Program Files (x86)/Windows Kits/10/bin/$V/x64/fxc.exe" /nologo /T ps_4_0 /O3 /E $e /D PASS_$e /Vn c_$e /Fh "$O/$e.h" smooth.hlsl; done
for e in Occlude Soften; do "/c/Program Files (x86)/Windows Kits/10/bin/$V/x64/fxc.exe" /nologo /T ps_4_0 /O3 /E $e /Vn c_$e /Fh "$O/$e.h" occlude.hlsl; done
for e in Light; do "/c/Program Files (x86)/Windows Kits/10/bin/$V/x64/fxc.exe" /nologo /T ps_4_0 /O3 /E $e /Vn c_$e /Fh "$O/$e.h" light.hlsl; done
for e in Bright Final; do "/c/Program Files (x86)/Windows Kits/10/bin/$V/x64/fxc.exe" /nologo /T ps_4_0 /O3 /E $e /Vn c_$e /Fh "$O/$e.h" color.hlsl; done
for f in uiscale test smoothtest; do "$L/clang" $CF "-I$O" -isystem stubs -isystem "$K/Include/$V/shared" -isystem "$K/Include/$V/um" -c $f.c -o "$O/$f.obj"; done
"$L/llvm-rc" /FO "$O/uiscale.res" uiscale.rc
"$L/lld-link" /nologo /dll /entry:DllMain /machine:x86 /nodefaultlib /safeseh:no /def:X3DAudio1_7.def "/libpath:$K/Lib/$V/um/x86" "/out:$O/X3DAudio1_7.dll" "/implib:$O/x3d.lib" "$O/uiscale.obj" "$O/uiscale.res" kernel32.lib user32.lib dxguid.lib uuid.lib
"$L/lld-link" /nologo /entry:Main /subsystem:console /machine:x86 /nodefaultlib /safeseh:no "/libpath:$K/Lib/$V/um/x86" "/out:$O/uiscaletest.exe" "$O/test.obj" "$O/x3d.lib" kernel32.lib user32.lib d3d10.lib dxguid.lib
"$L/lld-link" /nologo /entry:Main /subsystem:console /machine:x86 /nodefaultlib /safeseh:no "/libpath:$K/Lib/$V/um/x86" "/out:$O/smoothtest.exe" "$O/smoothtest.obj" "$O/x3d.lib" kernel32.lib user32.lib d3d10.lib dxguid.lib
