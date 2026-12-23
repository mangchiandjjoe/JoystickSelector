param(
    [string]$MingwBin = ""
)

$ErrorActionPreference = "Stop"

if (-not $MingwBin) {
    $pkg = [System.IO.Directory]::GetDirectories("$env:LOCALAPPDATA\Microsoft\WinGet\Packages", "*LLVM-MinGW*") | Select-Object -First 1
    if ($pkg) {
        $inner = [System.IO.Directory]::GetDirectories($pkg, "llvm-mingw*") | Select-Object -First 1
        if ($inner) {
            $MingwBin = Join-Path $inner "bin"
        }
    }
}

if (-not $MingwBin -or -not (Test-Path (Join-Path $MingwBin "x86_64-w64-mingw32-clang++.exe"))) {
    throw "Could not locate LLVM-MinGW bin directory. Pass -MingwBin <path>."
}

Write-Host "Using LLVM-MinGW: $MingwBin"

$nativeRoot = $PSScriptRoot
$commonCpp = Join-Path $nativeRoot "common\config.cpp"
$dinputDir = Join-Path $nativeRoot "dinput8"
$winmmDir = Join-Path $nativeRoot "winmm"
$xinputDir = Join-Path $nativeRoot "xinput"
$probeCpp = Join-Path $nativeRoot "test_harness\joy_probe.cpp"

# Generate winmm tables, .def, and x64/x86 assembly forwarding stubs
& (Join-Path $winmmDir "gen_winmm_forwards.ps1") -OutDir $winmmDir

$arches = @(
    @{ Name = "x64"; Compiler = (Join-Path $MingwBin "x86_64-w64-mingw32-clang++.exe"); Stubs = (Join-Path $winmmDir "winmm_stubs_x64.S"); ExtraLd = @() },
    @{ Name = "x86"; Compiler = (Join-Path $MingwBin "i686-w64-mingw32-clang++.exe");   Stubs = (Join-Path $winmmDir "winmm_stubs_x86.S"); ExtraLd = @("-Wl,--kill-at", "-Wl,--enable-stdcall-fixup") }
)

$commonFlags = @("-std=c++17", "-O2", "-Wall", "-Wextra", "-Wno-unused-parameter", "-Wno-microsoft-exception-spec", "-static", "-static-libgcc", "-static-libstdc++")

foreach ($a in $arches) {
    $distDir = Join-Path $nativeRoot "dist\$($a.Name)"
    if (-not (Test-Path $distDir)) {
        [void][System.IO.Directory]::CreateDirectory($distDir)
    }

    $cc = $a.Compiler
    Write-Host "=== Building $($a.Name) ==="

    # 1. dinput8.dll
    $argsDInput = @("-shared") + $commonFlags + $a.ExtraLd + @(
        (Join-Path $dinputDir "dinput8_proxy.cpp"),
        $commonCpp,
        (Join-Path $dinputDir "dinput8.def"),
        "-lole32", "-luuid", "-ldxguid",
        "-o", (Join-Path $distDir "dinput8.dll")
    )
    & $cc @argsDInput
    if ($LASTEXITCODE -ne 0) { throw "Failed building dinput8.dll ($($a.Name))" }

    # 2. winmm.dll
    $argsWinmm = @("-shared") + $commonFlags + $a.ExtraLd + @(
        (Join-Path $winmmDir "winmm_proxy.cpp"),
        $commonCpp,
        $a.Stubs,
        (Join-Path $winmmDir "winmm.def"),
        "-o", (Join-Path $distDir "winmm.dll")
    )
    & $cc @argsWinmm
    if ($LASTEXITCODE -ne 0) { throw "Failed building winmm.dll ($($a.Name))" }

    # 3. xinput1_4.dll, xinput1_3.dll, xinput9_1_0.dll
    foreach ($xi in @("xinput1_4", "xinput1_3", "xinput9_1_0")) {
        $argsXi = @("-shared") + $commonFlags + $a.ExtraLd + @(
            (Join-Path $xinputDir "xinput_proxy.cpp"),
            $commonCpp,
            (Join-Path $xinputDir "$xi.def"),
            "-o", (Join-Path $distDir "$xi.dll")
        )
        & $cc @argsXi
        if ($LASTEXITCODE -ne 0) { throw "Failed building $xi.dll ($($a.Name))" }
    }

    # 4. Test probe executable (joy_probe.exe)
    $argsProbe = $commonFlags + @(
        $probeCpp,
        "-ldinput8", "-ldxguid", "-lwinmm", "-lxinput1_4", "-lole32", "-luuid",
        "-o", (Join-Path $distDir "joy_probe.exe")
    )
    & $cc @argsProbe
    if ($LASTEXITCODE -ne 0) { throw "Failed building joy_probe.exe ($($a.Name))" }

    Write-Host "Built $($a.Name) artifacts in $distDir"
}

Write-Host "ALL NATIVE BUILDS SUCCEEDED."
