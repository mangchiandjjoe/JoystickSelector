.intel_syntax noprefix
.text
.extern _g_winmm_procs
.extern _ResolveWinmmProc

winmm_lazy_dispatch:
    push ecx
    push edx
    push eax
    call _ResolveWinmmProc
    add esp, 4
    pop edx
    pop ecx
    test eax, eax
    jz .Lwinmm_ret_zero
    jmp eax
.Lwinmm_ret_zero:
    ret

.globl _winmm_stub_mciExecute
_winmm_stub_mciExecute:
    mov eax, dword ptr [_g_winmm_procs + 0]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 0
    jmp winmm_lazy_dispatch
.globl _winmm_stub_CloseDriver
_winmm_stub_CloseDriver:
    mov eax, dword ptr [_g_winmm_procs + 4]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 1
    jmp winmm_lazy_dispatch
.globl _winmm_stub_DefDriverProc
_winmm_stub_DefDriverProc:
    mov eax, dword ptr [_g_winmm_procs + 8]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 2
    jmp winmm_lazy_dispatch
.globl _winmm_stub_DriverCallback
_winmm_stub_DriverCallback:
    mov eax, dword ptr [_g_winmm_procs + 12]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 3
    jmp winmm_lazy_dispatch
.globl _winmm_stub_DrvGetModuleHandle
_winmm_stub_DrvGetModuleHandle:
    mov eax, dword ptr [_g_winmm_procs + 16]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 4
    jmp winmm_lazy_dispatch
.globl _winmm_stub_GetDriverModuleHandle
_winmm_stub_GetDriverModuleHandle:
    mov eax, dword ptr [_g_winmm_procs + 20]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 5
    jmp winmm_lazy_dispatch
.globl _winmm_stub_OpenDriver
_winmm_stub_OpenDriver:
    mov eax, dword ptr [_g_winmm_procs + 24]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 6
    jmp winmm_lazy_dispatch
.globl _winmm_stub_PlaySound
_winmm_stub_PlaySound:
    mov eax, dword ptr [_g_winmm_procs + 28]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 7
    jmp winmm_lazy_dispatch
.globl _winmm_stub_PlaySoundA
_winmm_stub_PlaySoundA:
    mov eax, dword ptr [_g_winmm_procs + 32]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 8
    jmp winmm_lazy_dispatch
.globl _winmm_stub_PlaySoundW
_winmm_stub_PlaySoundW:
    mov eax, dword ptr [_g_winmm_procs + 36]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 9
    jmp winmm_lazy_dispatch
.globl _winmm_stub_SendDriverMessage
_winmm_stub_SendDriverMessage:
    mov eax, dword ptr [_g_winmm_procs + 40]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 10
    jmp winmm_lazy_dispatch
.globl _winmm_stub_WOWAppExit
_winmm_stub_WOWAppExit:
    mov eax, dword ptr [_g_winmm_procs + 44]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 11
    jmp winmm_lazy_dispatch
.globl _winmm_stub_auxGetDevCapsA
_winmm_stub_auxGetDevCapsA:
    mov eax, dword ptr [_g_winmm_procs + 48]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 12
    jmp winmm_lazy_dispatch
.globl _winmm_stub_auxGetDevCapsW
_winmm_stub_auxGetDevCapsW:
    mov eax, dword ptr [_g_winmm_procs + 52]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 13
    jmp winmm_lazy_dispatch
.globl _winmm_stub_auxGetNumDevs
_winmm_stub_auxGetNumDevs:
    mov eax, dword ptr [_g_winmm_procs + 56]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 14
    jmp winmm_lazy_dispatch
.globl _winmm_stub_auxGetVolume
_winmm_stub_auxGetVolume:
    mov eax, dword ptr [_g_winmm_procs + 60]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 15
    jmp winmm_lazy_dispatch
.globl _winmm_stub_auxOutMessage
_winmm_stub_auxOutMessage:
    mov eax, dword ptr [_g_winmm_procs + 64]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 16
    jmp winmm_lazy_dispatch
.globl _winmm_stub_auxSetVolume
_winmm_stub_auxSetVolume:
    mov eax, dword ptr [_g_winmm_procs + 68]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 17
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciDriverNotify
_winmm_stub_mciDriverNotify:
    mov eax, dword ptr [_g_winmm_procs + 72]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 18
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciDriverYield
_winmm_stub_mciDriverYield:
    mov eax, dword ptr [_g_winmm_procs + 76]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 19
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciFreeCommandResource
_winmm_stub_mciFreeCommandResource:
    mov eax, dword ptr [_g_winmm_procs + 80]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 20
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciGetCreatorTask
_winmm_stub_mciGetCreatorTask:
    mov eax, dword ptr [_g_winmm_procs + 84]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 21
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciGetDeviceIDA
_winmm_stub_mciGetDeviceIDA:
    mov eax, dword ptr [_g_winmm_procs + 88]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 22
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciGetDeviceIDFromElementIDA
_winmm_stub_mciGetDeviceIDFromElementIDA:
    mov eax, dword ptr [_g_winmm_procs + 92]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 23
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciGetDeviceIDFromElementIDW
_winmm_stub_mciGetDeviceIDFromElementIDW:
    mov eax, dword ptr [_g_winmm_procs + 96]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 24
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciGetDeviceIDW
_winmm_stub_mciGetDeviceIDW:
    mov eax, dword ptr [_g_winmm_procs + 100]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 25
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciGetDriverData
_winmm_stub_mciGetDriverData:
    mov eax, dword ptr [_g_winmm_procs + 104]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 26
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciGetErrorStringA
_winmm_stub_mciGetErrorStringA:
    mov eax, dword ptr [_g_winmm_procs + 108]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 27
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciGetErrorStringW
_winmm_stub_mciGetErrorStringW:
    mov eax, dword ptr [_g_winmm_procs + 112]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 28
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciGetYieldProc
_winmm_stub_mciGetYieldProc:
    mov eax, dword ptr [_g_winmm_procs + 116]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 29
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciLoadCommandResource
_winmm_stub_mciLoadCommandResource:
    mov eax, dword ptr [_g_winmm_procs + 120]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 30
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciSendCommandA
_winmm_stub_mciSendCommandA:
    mov eax, dword ptr [_g_winmm_procs + 124]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 31
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciSendCommandW
_winmm_stub_mciSendCommandW:
    mov eax, dword ptr [_g_winmm_procs + 128]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 32
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciSendStringA
_winmm_stub_mciSendStringA:
    mov eax, dword ptr [_g_winmm_procs + 132]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 33
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciSendStringW
_winmm_stub_mciSendStringW:
    mov eax, dword ptr [_g_winmm_procs + 136]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 34
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciSetDriverData
_winmm_stub_mciSetDriverData:
    mov eax, dword ptr [_g_winmm_procs + 140]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 35
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mciSetYieldProc
_winmm_stub_mciSetYieldProc:
    mov eax, dword ptr [_g_winmm_procs + 144]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 36
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiConnect
_winmm_stub_midiConnect:
    mov eax, dword ptr [_g_winmm_procs + 148]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 37
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiDisconnect
_winmm_stub_midiDisconnect:
    mov eax, dword ptr [_g_winmm_procs + 152]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 38
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInAddBuffer
_winmm_stub_midiInAddBuffer:
    mov eax, dword ptr [_g_winmm_procs + 156]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 39
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInClose
_winmm_stub_midiInClose:
    mov eax, dword ptr [_g_winmm_procs + 160]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 40
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInGetDevCapsA
_winmm_stub_midiInGetDevCapsA:
    mov eax, dword ptr [_g_winmm_procs + 164]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 41
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInGetDevCapsW
_winmm_stub_midiInGetDevCapsW:
    mov eax, dword ptr [_g_winmm_procs + 168]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 42
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInGetErrorTextA
_winmm_stub_midiInGetErrorTextA:
    mov eax, dword ptr [_g_winmm_procs + 172]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 43
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInGetErrorTextW
_winmm_stub_midiInGetErrorTextW:
    mov eax, dword ptr [_g_winmm_procs + 176]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 44
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInGetID
_winmm_stub_midiInGetID:
    mov eax, dword ptr [_g_winmm_procs + 180]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 45
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInGetNumDevs
_winmm_stub_midiInGetNumDevs:
    mov eax, dword ptr [_g_winmm_procs + 184]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 46
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInMessage
_winmm_stub_midiInMessage:
    mov eax, dword ptr [_g_winmm_procs + 188]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 47
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInOpen
_winmm_stub_midiInOpen:
    mov eax, dword ptr [_g_winmm_procs + 192]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 48
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInPrepareHeader
_winmm_stub_midiInPrepareHeader:
    mov eax, dword ptr [_g_winmm_procs + 196]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 49
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInReset
_winmm_stub_midiInReset:
    mov eax, dword ptr [_g_winmm_procs + 200]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 50
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInStart
_winmm_stub_midiInStart:
    mov eax, dword ptr [_g_winmm_procs + 204]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 51
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInStop
_winmm_stub_midiInStop:
    mov eax, dword ptr [_g_winmm_procs + 208]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 52
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiInUnprepareHeader
_winmm_stub_midiInUnprepareHeader:
    mov eax, dword ptr [_g_winmm_procs + 212]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 53
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutCacheDrumPatches
_winmm_stub_midiOutCacheDrumPatches:
    mov eax, dword ptr [_g_winmm_procs + 216]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 54
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutCachePatches
_winmm_stub_midiOutCachePatches:
    mov eax, dword ptr [_g_winmm_procs + 220]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 55
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutClose
_winmm_stub_midiOutClose:
    mov eax, dword ptr [_g_winmm_procs + 224]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 56
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutGetDevCapsA
_winmm_stub_midiOutGetDevCapsA:
    mov eax, dword ptr [_g_winmm_procs + 228]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 57
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutGetDevCapsW
_winmm_stub_midiOutGetDevCapsW:
    mov eax, dword ptr [_g_winmm_procs + 232]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 58
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutGetErrorTextA
_winmm_stub_midiOutGetErrorTextA:
    mov eax, dword ptr [_g_winmm_procs + 236]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 59
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutGetErrorTextW
_winmm_stub_midiOutGetErrorTextW:
    mov eax, dword ptr [_g_winmm_procs + 240]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 60
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutGetID
_winmm_stub_midiOutGetID:
    mov eax, dword ptr [_g_winmm_procs + 244]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 61
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutGetNumDevs
_winmm_stub_midiOutGetNumDevs:
    mov eax, dword ptr [_g_winmm_procs + 248]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 62
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutGetVolume
_winmm_stub_midiOutGetVolume:
    mov eax, dword ptr [_g_winmm_procs + 252]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 63
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutLongMsg
_winmm_stub_midiOutLongMsg:
    mov eax, dword ptr [_g_winmm_procs + 256]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 64
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutMessage
_winmm_stub_midiOutMessage:
    mov eax, dword ptr [_g_winmm_procs + 260]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 65
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutOpen
_winmm_stub_midiOutOpen:
    mov eax, dword ptr [_g_winmm_procs + 264]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 66
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutPrepareHeader
_winmm_stub_midiOutPrepareHeader:
    mov eax, dword ptr [_g_winmm_procs + 268]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 67
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutReset
_winmm_stub_midiOutReset:
    mov eax, dword ptr [_g_winmm_procs + 272]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 68
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutSetVolume
_winmm_stub_midiOutSetVolume:
    mov eax, dword ptr [_g_winmm_procs + 276]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 69
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutShortMsg
_winmm_stub_midiOutShortMsg:
    mov eax, dword ptr [_g_winmm_procs + 280]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 70
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiOutUnprepareHeader
_winmm_stub_midiOutUnprepareHeader:
    mov eax, dword ptr [_g_winmm_procs + 284]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 71
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiStreamClose
_winmm_stub_midiStreamClose:
    mov eax, dword ptr [_g_winmm_procs + 288]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 72
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiStreamOpen
_winmm_stub_midiStreamOpen:
    mov eax, dword ptr [_g_winmm_procs + 292]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 73
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiStreamOut
_winmm_stub_midiStreamOut:
    mov eax, dword ptr [_g_winmm_procs + 296]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 74
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiStreamPause
_winmm_stub_midiStreamPause:
    mov eax, dword ptr [_g_winmm_procs + 300]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 75
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiStreamPosition
_winmm_stub_midiStreamPosition:
    mov eax, dword ptr [_g_winmm_procs + 304]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 76
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiStreamProperty
_winmm_stub_midiStreamProperty:
    mov eax, dword ptr [_g_winmm_procs + 308]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 77
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiStreamRestart
_winmm_stub_midiStreamRestart:
    mov eax, dword ptr [_g_winmm_procs + 312]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 78
    jmp winmm_lazy_dispatch
.globl _winmm_stub_midiStreamStop
_winmm_stub_midiStreamStop:
    mov eax, dword ptr [_g_winmm_procs + 316]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 79
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerClose
_winmm_stub_mixerClose:
    mov eax, dword ptr [_g_winmm_procs + 320]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 80
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetControlDetailsA
_winmm_stub_mixerGetControlDetailsA:
    mov eax, dword ptr [_g_winmm_procs + 324]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 81
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetControlDetailsW
_winmm_stub_mixerGetControlDetailsW:
    mov eax, dword ptr [_g_winmm_procs + 328]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 82
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetDevCapsA
_winmm_stub_mixerGetDevCapsA:
    mov eax, dword ptr [_g_winmm_procs + 332]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 83
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetDevCapsW
_winmm_stub_mixerGetDevCapsW:
    mov eax, dword ptr [_g_winmm_procs + 336]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 84
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetID
_winmm_stub_mixerGetID:
    mov eax, dword ptr [_g_winmm_procs + 340]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 85
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetLineControlsA
_winmm_stub_mixerGetLineControlsA:
    mov eax, dword ptr [_g_winmm_procs + 344]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 86
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetLineControlsW
_winmm_stub_mixerGetLineControlsW:
    mov eax, dword ptr [_g_winmm_procs + 348]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 87
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetLineInfoA
_winmm_stub_mixerGetLineInfoA:
    mov eax, dword ptr [_g_winmm_procs + 352]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 88
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetLineInfoW
_winmm_stub_mixerGetLineInfoW:
    mov eax, dword ptr [_g_winmm_procs + 356]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 89
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerGetNumDevs
_winmm_stub_mixerGetNumDevs:
    mov eax, dword ptr [_g_winmm_procs + 360]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 90
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerMessage
_winmm_stub_mixerMessage:
    mov eax, dword ptr [_g_winmm_procs + 364]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 91
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerOpen
_winmm_stub_mixerOpen:
    mov eax, dword ptr [_g_winmm_procs + 368]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 92
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mixerSetControlDetails
_winmm_stub_mixerSetControlDetails:
    mov eax, dword ptr [_g_winmm_procs + 372]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 93
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmDrvInstall
_winmm_stub_mmDrvInstall:
    mov eax, dword ptr [_g_winmm_procs + 376]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 94
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmGetCurrentTask
_winmm_stub_mmGetCurrentTask:
    mov eax, dword ptr [_g_winmm_procs + 380]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 95
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmTaskBlock
_winmm_stub_mmTaskBlock:
    mov eax, dword ptr [_g_winmm_procs + 384]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 96
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmTaskCreate
_winmm_stub_mmTaskCreate:
    mov eax, dword ptr [_g_winmm_procs + 388]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 97
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmTaskSignal
_winmm_stub_mmTaskSignal:
    mov eax, dword ptr [_g_winmm_procs + 392]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 98
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmTaskYield
_winmm_stub_mmTaskYield:
    mov eax, dword ptr [_g_winmm_procs + 396]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 99
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioAdvance
_winmm_stub_mmioAdvance:
    mov eax, dword ptr [_g_winmm_procs + 400]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 100
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioAscend
_winmm_stub_mmioAscend:
    mov eax, dword ptr [_g_winmm_procs + 404]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 101
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioClose
_winmm_stub_mmioClose:
    mov eax, dword ptr [_g_winmm_procs + 408]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 102
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioCreateChunk
_winmm_stub_mmioCreateChunk:
    mov eax, dword ptr [_g_winmm_procs + 412]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 103
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioDescend
_winmm_stub_mmioDescend:
    mov eax, dword ptr [_g_winmm_procs + 416]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 104
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioFlush
_winmm_stub_mmioFlush:
    mov eax, dword ptr [_g_winmm_procs + 420]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 105
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioGetInfo
_winmm_stub_mmioGetInfo:
    mov eax, dword ptr [_g_winmm_procs + 424]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 106
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioInstallIOProcA
_winmm_stub_mmioInstallIOProcA:
    mov eax, dword ptr [_g_winmm_procs + 428]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 107
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioInstallIOProcW
_winmm_stub_mmioInstallIOProcW:
    mov eax, dword ptr [_g_winmm_procs + 432]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 108
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioOpenA
_winmm_stub_mmioOpenA:
    mov eax, dword ptr [_g_winmm_procs + 436]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 109
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioOpenW
_winmm_stub_mmioOpenW:
    mov eax, dword ptr [_g_winmm_procs + 440]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 110
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioRead
_winmm_stub_mmioRead:
    mov eax, dword ptr [_g_winmm_procs + 444]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 111
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioRenameA
_winmm_stub_mmioRenameA:
    mov eax, dword ptr [_g_winmm_procs + 448]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 112
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioRenameW
_winmm_stub_mmioRenameW:
    mov eax, dword ptr [_g_winmm_procs + 452]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 113
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioSeek
_winmm_stub_mmioSeek:
    mov eax, dword ptr [_g_winmm_procs + 456]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 114
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioSendMessage
_winmm_stub_mmioSendMessage:
    mov eax, dword ptr [_g_winmm_procs + 460]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 115
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioSetBuffer
_winmm_stub_mmioSetBuffer:
    mov eax, dword ptr [_g_winmm_procs + 464]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 116
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioSetInfo
_winmm_stub_mmioSetInfo:
    mov eax, dword ptr [_g_winmm_procs + 468]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 117
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioStringToFOURCCA
_winmm_stub_mmioStringToFOURCCA:
    mov eax, dword ptr [_g_winmm_procs + 472]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 118
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioStringToFOURCCW
_winmm_stub_mmioStringToFOURCCW:
    mov eax, dword ptr [_g_winmm_procs + 476]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 119
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmioWrite
_winmm_stub_mmioWrite:
    mov eax, dword ptr [_g_winmm_procs + 480]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 120
    jmp winmm_lazy_dispatch
.globl _winmm_stub_mmsystemGetVersion
_winmm_stub_mmsystemGetVersion:
    mov eax, dword ptr [_g_winmm_procs + 484]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 121
    jmp winmm_lazy_dispatch
.globl _winmm_stub_sndPlaySoundA
_winmm_stub_sndPlaySoundA:
    mov eax, dword ptr [_g_winmm_procs + 488]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 122
    jmp winmm_lazy_dispatch
.globl _winmm_stub_sndPlaySoundW
_winmm_stub_sndPlaySoundW:
    mov eax, dword ptr [_g_winmm_procs + 492]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 123
    jmp winmm_lazy_dispatch
.globl _winmm_stub_timeBeginPeriod
_winmm_stub_timeBeginPeriod:
    mov eax, dword ptr [_g_winmm_procs + 496]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 124
    jmp winmm_lazy_dispatch
.globl _winmm_stub_timeEndPeriod
_winmm_stub_timeEndPeriod:
    mov eax, dword ptr [_g_winmm_procs + 500]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 125
    jmp winmm_lazy_dispatch
.globl _winmm_stub_timeGetDevCaps
_winmm_stub_timeGetDevCaps:
    mov eax, dword ptr [_g_winmm_procs + 504]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 126
    jmp winmm_lazy_dispatch
.globl _winmm_stub_timeGetSystemTime
_winmm_stub_timeGetSystemTime:
    mov eax, dword ptr [_g_winmm_procs + 508]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 127
    jmp winmm_lazy_dispatch
.globl _winmm_stub_timeGetTime
_winmm_stub_timeGetTime:
    mov eax, dword ptr [_g_winmm_procs + 512]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 128
    jmp winmm_lazy_dispatch
.globl _winmm_stub_timeKillEvent
_winmm_stub_timeKillEvent:
    mov eax, dword ptr [_g_winmm_procs + 516]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 129
    jmp winmm_lazy_dispatch
.globl _winmm_stub_timeSetEvent
_winmm_stub_timeSetEvent:
    mov eax, dword ptr [_g_winmm_procs + 520]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 130
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInAddBuffer
_winmm_stub_waveInAddBuffer:
    mov eax, dword ptr [_g_winmm_procs + 524]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 131
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInClose
_winmm_stub_waveInClose:
    mov eax, dword ptr [_g_winmm_procs + 528]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 132
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInGetDevCapsA
_winmm_stub_waveInGetDevCapsA:
    mov eax, dword ptr [_g_winmm_procs + 532]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 133
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInGetDevCapsW
_winmm_stub_waveInGetDevCapsW:
    mov eax, dword ptr [_g_winmm_procs + 536]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 134
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInGetErrorTextA
_winmm_stub_waveInGetErrorTextA:
    mov eax, dword ptr [_g_winmm_procs + 540]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 135
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInGetErrorTextW
_winmm_stub_waveInGetErrorTextW:
    mov eax, dword ptr [_g_winmm_procs + 544]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 136
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInGetID
_winmm_stub_waveInGetID:
    mov eax, dword ptr [_g_winmm_procs + 548]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 137
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInGetNumDevs
_winmm_stub_waveInGetNumDevs:
    mov eax, dword ptr [_g_winmm_procs + 552]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 138
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInGetPosition
_winmm_stub_waveInGetPosition:
    mov eax, dword ptr [_g_winmm_procs + 556]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 139
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInMessage
_winmm_stub_waveInMessage:
    mov eax, dword ptr [_g_winmm_procs + 560]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 140
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInOpen
_winmm_stub_waveInOpen:
    mov eax, dword ptr [_g_winmm_procs + 564]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 141
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInPrepareHeader
_winmm_stub_waveInPrepareHeader:
    mov eax, dword ptr [_g_winmm_procs + 568]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 142
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInReset
_winmm_stub_waveInReset:
    mov eax, dword ptr [_g_winmm_procs + 572]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 143
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInStart
_winmm_stub_waveInStart:
    mov eax, dword ptr [_g_winmm_procs + 576]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 144
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInStop
_winmm_stub_waveInStop:
    mov eax, dword ptr [_g_winmm_procs + 580]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 145
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveInUnprepareHeader
_winmm_stub_waveInUnprepareHeader:
    mov eax, dword ptr [_g_winmm_procs + 584]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 146
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutBreakLoop
_winmm_stub_waveOutBreakLoop:
    mov eax, dword ptr [_g_winmm_procs + 588]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 147
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutClose
_winmm_stub_waveOutClose:
    mov eax, dword ptr [_g_winmm_procs + 592]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 148
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetDevCapsA
_winmm_stub_waveOutGetDevCapsA:
    mov eax, dword ptr [_g_winmm_procs + 596]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 149
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetDevCapsW
_winmm_stub_waveOutGetDevCapsW:
    mov eax, dword ptr [_g_winmm_procs + 600]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 150
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetErrorTextA
_winmm_stub_waveOutGetErrorTextA:
    mov eax, dword ptr [_g_winmm_procs + 604]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 151
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetErrorTextW
_winmm_stub_waveOutGetErrorTextW:
    mov eax, dword ptr [_g_winmm_procs + 608]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 152
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetID
_winmm_stub_waveOutGetID:
    mov eax, dword ptr [_g_winmm_procs + 612]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 153
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetNumDevs
_winmm_stub_waveOutGetNumDevs:
    mov eax, dword ptr [_g_winmm_procs + 616]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 154
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetPitch
_winmm_stub_waveOutGetPitch:
    mov eax, dword ptr [_g_winmm_procs + 620]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 155
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetPlaybackRate
_winmm_stub_waveOutGetPlaybackRate:
    mov eax, dword ptr [_g_winmm_procs + 624]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 156
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetPosition
_winmm_stub_waveOutGetPosition:
    mov eax, dword ptr [_g_winmm_procs + 628]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 157
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutGetVolume
_winmm_stub_waveOutGetVolume:
    mov eax, dword ptr [_g_winmm_procs + 632]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 158
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutMessage
_winmm_stub_waveOutMessage:
    mov eax, dword ptr [_g_winmm_procs + 636]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 159
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutOpen
_winmm_stub_waveOutOpen:
    mov eax, dword ptr [_g_winmm_procs + 640]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 160
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutPause
_winmm_stub_waveOutPause:
    mov eax, dword ptr [_g_winmm_procs + 644]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 161
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutPrepareHeader
_winmm_stub_waveOutPrepareHeader:
    mov eax, dword ptr [_g_winmm_procs + 648]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 162
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutReset
_winmm_stub_waveOutReset:
    mov eax, dword ptr [_g_winmm_procs + 652]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 163
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutRestart
_winmm_stub_waveOutRestart:
    mov eax, dword ptr [_g_winmm_procs + 656]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 164
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutSetPitch
_winmm_stub_waveOutSetPitch:
    mov eax, dword ptr [_g_winmm_procs + 660]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 165
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutSetPlaybackRate
_winmm_stub_waveOutSetPlaybackRate:
    mov eax, dword ptr [_g_winmm_procs + 664]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 166
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutSetVolume
_winmm_stub_waveOutSetVolume:
    mov eax, dword ptr [_g_winmm_procs + 668]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 167
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutUnprepareHeader
_winmm_stub_waveOutUnprepareHeader:
    mov eax, dword ptr [_g_winmm_procs + 672]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 168
    jmp winmm_lazy_dispatch
.globl _winmm_stub_waveOutWrite
_winmm_stub_waveOutWrite:
    mov eax, dword ptr [_g_winmm_procs + 676]
    test eax, eax
    jz 1f
    jmp eax
1:
    mov eax, 169
    jmp winmm_lazy_dispatch
