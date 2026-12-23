param(
    [string]$OutDir = $PSScriptRoot
)

$ErrorActionPreference = "Stop"

# Exact WinMM exports (non-joystick) with their standard Windows ordinals
$forwarded = @(
    @{ Name = "mciExecute"; Ord = 3 },
    @{ Name = "CloseDriver"; Ord = 4 },
    @{ Name = "DefDriverProc"; Ord = 5 },
    @{ Name = "DriverCallback"; Ord = 6 },
    @{ Name = "DrvGetModuleHandle"; Ord = 7 },
    @{ Name = "GetDriverModuleHandle"; Ord = 8 },
    @{ Name = "OpenDriver"; Ord = 9 },
    @{ Name = "PlaySound"; Ord = 10 },
    @{ Name = "PlaySoundA"; Ord = 11 },
    @{ Name = "PlaySoundW"; Ord = 12 },
    @{ Name = "SendDriverMessage"; Ord = 13 },
    @{ Name = "WOWAppExit"; Ord = 14 },
    @{ Name = "auxGetDevCapsA"; Ord = 15 },
    @{ Name = "auxGetDevCapsW"; Ord = 16 },
    @{ Name = "auxGetNumDevs"; Ord = 17 },
    @{ Name = "auxGetVolume"; Ord = 18 },
    @{ Name = "auxOutMessage"; Ord = 19 },
    @{ Name = "auxSetVolume"; Ord = 20 },
    @{ Name = "mciDriverNotify"; Ord = 31 },
    @{ Name = "mciDriverYield"; Ord = 32 },
    @{ Name = "mciFreeCommandResource"; Ord = 33 },
    @{ Name = "mciGetCreatorTask"; Ord = 34 },
    @{ Name = "mciGetDeviceIDA"; Ord = 35 },
    @{ Name = "mciGetDeviceIDFromElementIDA"; Ord = 36 },
    @{ Name = "mciGetDeviceIDFromElementIDW"; Ord = 37 },
    @{ Name = "mciGetDeviceIDW"; Ord = 38 },
    @{ Name = "mciGetDriverData"; Ord = 39 },
    @{ Name = "mciGetErrorStringA"; Ord = 40 },
    @{ Name = "mciGetErrorStringW"; Ord = 41 },
    @{ Name = "mciGetYieldProc"; Ord = 42 },
    @{ Name = "mciLoadCommandResource"; Ord = 43 },
    @{ Name = "mciSendCommandA"; Ord = 44 },
    @{ Name = "mciSendCommandW"; Ord = 45 },
    @{ Name = "mciSendStringA"; Ord = 46 },
    @{ Name = "mciSendStringW"; Ord = 47 },
    @{ Name = "mciSetDriverData"; Ord = 48 },
    @{ Name = "mciSetYieldProc"; Ord = 49 },
    @{ Name = "midiConnect"; Ord = 50 },
    @{ Name = "midiDisconnect"; Ord = 51 },
    @{ Name = "midiInAddBuffer"; Ord = 52 },
    @{ Name = "midiInClose"; Ord = 53 },
    @{ Name = "midiInGetDevCapsA"; Ord = 54 },
    @{ Name = "midiInGetDevCapsW"; Ord = 55 },
    @{ Name = "midiInGetErrorTextA"; Ord = 56 },
    @{ Name = "midiInGetErrorTextW"; Ord = 57 },
    @{ Name = "midiInGetID"; Ord = 58 },
    @{ Name = "midiInGetNumDevs"; Ord = 59 },
    @{ Name = "midiInMessage"; Ord = 60 },
    @{ Name = "midiInOpen"; Ord = 61 },
    @{ Name = "midiInPrepareHeader"; Ord = 62 },
    @{ Name = "midiInReset"; Ord = 63 },
    @{ Name = "midiInStart"; Ord = 64 },
    @{ Name = "midiInStop"; Ord = 65 },
    @{ Name = "midiInUnprepareHeader"; Ord = 66 },
    @{ Name = "midiOutCacheDrumPatches"; Ord = 67 },
    @{ Name = "midiOutCachePatches"; Ord = 68 },
    @{ Name = "midiOutClose"; Ord = 69 },
    @{ Name = "midiOutGetDevCapsA"; Ord = 70 },
    @{ Name = "midiOutGetDevCapsW"; Ord = 71 },
    @{ Name = "midiOutGetErrorTextA"; Ord = 72 },
    @{ Name = "midiOutGetErrorTextW"; Ord = 73 },
    @{ Name = "midiOutGetID"; Ord = 74 },
    @{ Name = "midiOutGetNumDevs"; Ord = 75 },
    @{ Name = "midiOutGetVolume"; Ord = 76 },
    @{ Name = "midiOutLongMsg"; Ord = 77 },
    @{ Name = "midiOutMessage"; Ord = 78 },
    @{ Name = "midiOutOpen"; Ord = 79 },
    @{ Name = "midiOutPrepareHeader"; Ord = 80 },
    @{ Name = "midiOutReset"; Ord = 81 },
    @{ Name = "midiOutSetVolume"; Ord = 82 },
    @{ Name = "midiOutShortMsg"; Ord = 83 },
    @{ Name = "midiOutUnprepareHeader"; Ord = 84 },
    @{ Name = "midiStreamClose"; Ord = 85 },
    @{ Name = "midiStreamOpen"; Ord = 86 },
    @{ Name = "midiStreamOut"; Ord = 87 },
    @{ Name = "midiStreamPause"; Ord = 88 },
    @{ Name = "midiStreamPosition"; Ord = 89 },
    @{ Name = "midiStreamProperty"; Ord = 90 },
    @{ Name = "midiStreamRestart"; Ord = 91 },
    @{ Name = "midiStreamStop"; Ord = 92 },
    @{ Name = "mixerClose"; Ord = 93 },
    @{ Name = "mixerGetControlDetailsA"; Ord = 94 },
    @{ Name = "mixerGetControlDetailsW"; Ord = 95 },
    @{ Name = "mixerGetDevCapsA"; Ord = 96 },
    @{ Name = "mixerGetDevCapsW"; Ord = 97 },
    @{ Name = "mixerGetID"; Ord = 98 },
    @{ Name = "mixerGetLineControlsA"; Ord = 99 },
    @{ Name = "mixerGetLineControlsW"; Ord = 100 },
    @{ Name = "mixerGetLineInfoA"; Ord = 101 },
    @{ Name = "mixerGetLineInfoW"; Ord = 102 },
    @{ Name = "mixerGetNumDevs"; Ord = 103 },
    @{ Name = "mixerMessage"; Ord = 104 },
    @{ Name = "mixerOpen"; Ord = 105 },
    @{ Name = "mixerSetControlDetails"; Ord = 106 },
    @{ Name = "mmDrvInstall"; Ord = 107 },
    @{ Name = "mmGetCurrentTask"; Ord = 108 },
    @{ Name = "mmTaskBlock"; Ord = 109 },
    @{ Name = "mmTaskCreate"; Ord = 110 },
    @{ Name = "mmTaskSignal"; Ord = 111 },
    @{ Name = "mmTaskYield"; Ord = 112 },
    @{ Name = "mmioAdvance"; Ord = 113 },
    @{ Name = "mmioAscend"; Ord = 114 },
    @{ Name = "mmioClose"; Ord = 115 },
    @{ Name = "mmioCreateChunk"; Ord = 116 },
    @{ Name = "mmioDescend"; Ord = 117 },
    @{ Name = "mmioFlush"; Ord = 118 },
    @{ Name = "mmioGetInfo"; Ord = 119 },
    @{ Name = "mmioInstallIOProcA"; Ord = 120 },
    @{ Name = "mmioInstallIOProcW"; Ord = 121 },
    @{ Name = "mmioOpenA"; Ord = 122 },
    @{ Name = "mmioOpenW"; Ord = 123 },
    @{ Name = "mmioRead"; Ord = 124 },
    @{ Name = "mmioRenameA"; Ord = 125 },
    @{ Name = "mmioRenameW"; Ord = 126 },
    @{ Name = "mmioSeek"; Ord = 127 },
    @{ Name = "mmioSendMessage"; Ord = 128 },
    @{ Name = "mmioSetBuffer"; Ord = 129 },
    @{ Name = "mmioSetInfo"; Ord = 130 },
    @{ Name = "mmioStringToFOURCCA"; Ord = 131 },
    @{ Name = "mmioStringToFOURCCW"; Ord = 132 },
    @{ Name = "mmioWrite"; Ord = 133 },
    @{ Name = "mmsystemGetVersion"; Ord = 134 },
    @{ Name = "sndPlaySoundA"; Ord = 135 },
    @{ Name = "sndPlaySoundW"; Ord = 136 },
    @{ Name = "timeBeginPeriod"; Ord = 137 },
    @{ Name = "timeEndPeriod"; Ord = 138 },
    @{ Name = "timeGetDevCaps"; Ord = 139 },
    @{ Name = "timeGetSystemTime"; Ord = 140 },
    @{ Name = "timeGetTime"; Ord = 141 },
    @{ Name = "timeKillEvent"; Ord = 142 },
    @{ Name = "timeSetEvent"; Ord = 143 },
    @{ Name = "waveInAddBuffer"; Ord = 144 },
    @{ Name = "waveInClose"; Ord = 145 },
    @{ Name = "waveInGetDevCapsA"; Ord = 146 },
    @{ Name = "waveInGetDevCapsW"; Ord = 147 },
    @{ Name = "waveInGetErrorTextA"; Ord = 148 },
    @{ Name = "waveInGetErrorTextW"; Ord = 149 },
    @{ Name = "waveInGetID"; Ord = 150 },
    @{ Name = "waveInGetNumDevs"; Ord = 151 },
    @{ Name = "waveInGetPosition"; Ord = 152 },
    @{ Name = "waveInMessage"; Ord = 153 },
    @{ Name = "waveInOpen"; Ord = 154 },
    @{ Name = "waveInPrepareHeader"; Ord = 155 },
    @{ Name = "waveInReset"; Ord = 156 },
    @{ Name = "waveInStart"; Ord = 157 },
    @{ Name = "waveInStop"; Ord = 158 },
    @{ Name = "waveInUnprepareHeader"; Ord = 159 },
    @{ Name = "waveOutBreakLoop"; Ord = 160 },
    @{ Name = "waveOutClose"; Ord = 161 },
    @{ Name = "waveOutGetDevCapsA"; Ord = 162 },
    @{ Name = "waveOutGetDevCapsW"; Ord = 163 },
    @{ Name = "waveOutGetErrorTextA"; Ord = 164 },
    @{ Name = "waveOutGetErrorTextW"; Ord = 165 },
    @{ Name = "waveOutGetID"; Ord = 166 },
    @{ Name = "waveOutGetNumDevs"; Ord = 167 },
    @{ Name = "waveOutGetPitch"; Ord = 168 },
    @{ Name = "waveOutGetPlaybackRate"; Ord = 169 },
    @{ Name = "waveOutGetPosition"; Ord = 170 },
    @{ Name = "waveOutGetVolume"; Ord = 171 },
    @{ Name = "waveOutMessage"; Ord = 172 },
    @{ Name = "waveOutOpen"; Ord = 173 },
    @{ Name = "waveOutPause"; Ord = 174 },
    @{ Name = "waveOutPrepareHeader"; Ord = 175 },
    @{ Name = "waveOutReset"; Ord = 176 },
    @{ Name = "waveOutRestart"; Ord = 177 },
    @{ Name = "waveOutSetPitch"; Ord = 178 },
    @{ Name = "waveOutSetPlaybackRate"; Ord = 179 },
    @{ Name = "waveOutSetVolume"; Ord = 180 },
    @{ Name = "waveOutUnprepareHeader"; Ord = 181 },
    @{ Name = "waveOutWrite"; Ord = 182 }
)

# 1. Generate winmm_table.inc
$tableLines = New-Object System.Collections.Generic.List[string]
$tableLines.Add("// Auto-generated by gen_winmm_forwards.ps1")
$tableLines.Add("static const size_t kWinmmForwardCount = $($forwarded.Count);")
$tableLines.Add("static const char* const kWinmmForwardNames[kWinmmForwardCount] = {")
foreach ($f in $forwarded) {
    $tableLines.Add("    `"$($f.Name)`",")
}
$tableLines.Add("};")
[System.IO.File]::WriteAllLines((Join-Path $OutDir "winmm_table.inc"), $tableLines)

# 2. Generate winmm.def
$defLines = New-Object System.Collections.Generic.List[string]
$defLines.Add("LIBRARY winmm")
$defLines.Add("EXPORTS")
$defLines.Add("    joyConfigChanged = Proxy_joyConfigChanged @21")
$defLines.Add("    joyGetDevCapsA = Proxy_joyGetDevCapsA @22")
$defLines.Add("    joyGetDevCapsW = Proxy_joyGetDevCapsW @23")
$defLines.Add("    joyGetNumDevs = Proxy_joyGetNumDevs @24")
$defLines.Add("    joyGetPos = Proxy_joyGetPos @25")
$defLines.Add("    joyGetPosEx = Proxy_joyGetPosEx @26")
$defLines.Add("    joyGetThreshold = Proxy_joyGetThreshold @27")
$defLines.Add("    joyReleaseCapture = Proxy_joyReleaseCapture @28")
$defLines.Add("    joySetCapture = Proxy_joySetCapture @29")
$defLines.Add("    joySetThreshold = Proxy_joySetThreshold @30")
foreach ($f in $forwarded) {
    $defLines.Add("    $($f.Name) = winmm_stub_$($f.Name) @$($f.Ord)")
}
$defLines.Add("    JoyOrder_GetProxySignature")
[System.IO.File]::WriteAllLines((Join-Path $OutDir "winmm.def"), $defLines)

# 3. Generate winmm_stubs_x64.S (Intel syntax)
$x64 = New-Object System.Collections.Generic.List[string]
$x64.Add(".intel_syntax noprefix")
$x64.Add(".text")
$x64.Add(".extern g_winmm_procs")
$x64.Add(".extern ResolveWinmmProc")
$x64.Add("")
$x64.Add("winmm_lazy_dispatch:")
$x64.Add("    sub rsp, 136")
$x64.Add("    mov qword ptr [rsp + 32], rcx")
$x64.Add("    mov qword ptr [rsp + 40], rdx")
$x64.Add("    mov qword ptr [rsp + 48], r8")
$x64.Add("    mov qword ptr [rsp + 56], r9")
$x64.Add("    movaps xmmword ptr [rsp + 64], xmm0")
$x64.Add("    movaps xmmword ptr [rsp + 80], xmm1")
$x64.Add("    movaps xmmword ptr [rsp + 96], xmm2")
$x64.Add("    movaps xmmword ptr [rsp + 112], xmm3")
$x64.Add("    mov rcx, r10")
$x64.Add("    call ResolveWinmmProc")
$x64.Add("    movaps xmm3, xmmword ptr [rsp + 112]")
$x64.Add("    movaps xmm2, xmmword ptr [rsp + 96]")
$x64.Add("    movaps xmm1, xmmword ptr [rsp + 80]")
$x64.Add("    movaps xmm0, xmmword ptr [rsp + 64]")
$x64.Add("    mov r9, qword ptr [rsp + 56]")
$x64.Add("    mov r8, qword ptr [rsp + 48]")
$x64.Add("    mov rdx, qword ptr [rsp + 40]")
$x64.Add("    mov rcx, qword ptr [rsp + 32]")
$x64.Add("    add rsp, 136")
$x64.Add("    test rax, rax")
$x64.Add("    jz .Lwinmm_ret_zero")
$x64.Add("    jmp rax")
$x64.Add(".Lwinmm_ret_zero:")
$x64.Add("    ret")
$x64.Add("")
for ($i = 0; $i -lt $forwarded.Count; $i++) {
    $name = $forwarded[$i].Name
    $offset = $i * 8
    $x64.Add(".globl winmm_stub_$name")
    $x64.Add("winmm_stub_${name}:")
    $x64.Add("    mov rax, qword ptr [rip + g_winmm_procs + $offset]")
    $x64.Add("    test rax, rax")
    $x64.Add("    jz 1f")
    $x64.Add("    jmp rax")
    $x64.Add("1:")
    $x64.Add("    mov r10d, $i")
    $x64.Add("    jmp winmm_lazy_dispatch")
}
[System.IO.File]::WriteAllLines((Join-Path $OutDir "winmm_stubs_x64.S"), $x64)

# 4. Generate winmm_stubs_x86.S (Intel syntax, leading underscore for cdecl/i686)
$x86 = New-Object System.Collections.Generic.List[string]
$x86.Add(".intel_syntax noprefix")
$x86.Add(".text")
$x86.Add(".extern _g_winmm_procs")
$x86.Add(".extern _ResolveWinmmProc")
$x86.Add("")
$x86.Add("winmm_lazy_dispatch:")
$x86.Add("    push ecx")
$x86.Add("    push edx")
$x86.Add("    push eax")
$x86.Add("    call _ResolveWinmmProc")
$x86.Add("    add esp, 4")
$x86.Add("    pop edx")
$x86.Add("    pop ecx")
$x86.Add("    test eax, eax")
$x86.Add("    jz .Lwinmm_ret_zero")
$x86.Add("    jmp eax")
$x86.Add(".Lwinmm_ret_zero:")
$x86.Add("    ret")
$x86.Add("")
for ($i = 0; $i -lt $forwarded.Count; $i++) {
    $name = $forwarded[$i].Name
    $offset = $i * 4
    $x86.Add(".globl _winmm_stub_$name")
    $x86.Add("_winmm_stub_${name}:")
    $x86.Add("    mov eax, dword ptr [_g_winmm_procs + $offset]")
    $x86.Add("    test eax, eax")
    $x86.Add("    jz 1f")
    $x86.Add("    jmp eax")
    $x86.Add("1:")
    $x86.Add("    mov eax, $i")
    $x86.Add("    jmp winmm_lazy_dispatch")
}
[System.IO.File]::WriteAllLines((Join-Path $OutDir "winmm_stubs_x86.S"), $x86)

Write-Host "Generated winmm forward tables and stubs for $($forwarded.Count) functions."
