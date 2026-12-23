.intel_syntax noprefix
.text
.extern g_winmm_procs
.extern ResolveWinmmProc

winmm_lazy_dispatch:
    sub rsp, 136
    mov qword ptr [rsp + 32], rcx
    mov qword ptr [rsp + 40], rdx
    mov qword ptr [rsp + 48], r8
    mov qword ptr [rsp + 56], r9
    movaps xmmword ptr [rsp + 64], xmm0
    movaps xmmword ptr [rsp + 80], xmm1
    movaps xmmword ptr [rsp + 96], xmm2
    movaps xmmword ptr [rsp + 112], xmm3
    mov rcx, r10
    call ResolveWinmmProc
    movaps xmm3, xmmword ptr [rsp + 112]
    movaps xmm2, xmmword ptr [rsp + 96]
    movaps xmm1, xmmword ptr [rsp + 80]
    movaps xmm0, xmmword ptr [rsp + 64]
    mov r9, qword ptr [rsp + 56]
    mov r8, qword ptr [rsp + 48]
    mov rdx, qword ptr [rsp + 40]
    mov rcx, qword ptr [rsp + 32]
    add rsp, 136
    test rax, rax
    jz .Lwinmm_ret_zero
    jmp rax
.Lwinmm_ret_zero:
    ret

.globl winmm_stub_mciExecute
winmm_stub_mciExecute:
    mov rax, qword ptr [rip + g_winmm_procs + 0]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 0
    jmp winmm_lazy_dispatch
.globl winmm_stub_CloseDriver
winmm_stub_CloseDriver:
    mov rax, qword ptr [rip + g_winmm_procs + 8]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 1
    jmp winmm_lazy_dispatch
.globl winmm_stub_DefDriverProc
winmm_stub_DefDriverProc:
    mov rax, qword ptr [rip + g_winmm_procs + 16]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 2
    jmp winmm_lazy_dispatch
.globl winmm_stub_DriverCallback
winmm_stub_DriverCallback:
    mov rax, qword ptr [rip + g_winmm_procs + 24]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 3
    jmp winmm_lazy_dispatch
.globl winmm_stub_DrvGetModuleHandle
winmm_stub_DrvGetModuleHandle:
    mov rax, qword ptr [rip + g_winmm_procs + 32]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 4
    jmp winmm_lazy_dispatch
.globl winmm_stub_GetDriverModuleHandle
winmm_stub_GetDriverModuleHandle:
    mov rax, qword ptr [rip + g_winmm_procs + 40]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 5
    jmp winmm_lazy_dispatch
.globl winmm_stub_OpenDriver
winmm_stub_OpenDriver:
    mov rax, qword ptr [rip + g_winmm_procs + 48]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 6
    jmp winmm_lazy_dispatch
.globl winmm_stub_PlaySound
winmm_stub_PlaySound:
    mov rax, qword ptr [rip + g_winmm_procs + 56]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 7
    jmp winmm_lazy_dispatch
.globl winmm_stub_PlaySoundA
winmm_stub_PlaySoundA:
    mov rax, qword ptr [rip + g_winmm_procs + 64]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 8
    jmp winmm_lazy_dispatch
.globl winmm_stub_PlaySoundW
winmm_stub_PlaySoundW:
    mov rax, qword ptr [rip + g_winmm_procs + 72]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 9
    jmp winmm_lazy_dispatch
.globl winmm_stub_SendDriverMessage
winmm_stub_SendDriverMessage:
    mov rax, qword ptr [rip + g_winmm_procs + 80]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 10
    jmp winmm_lazy_dispatch
.globl winmm_stub_WOWAppExit
winmm_stub_WOWAppExit:
    mov rax, qword ptr [rip + g_winmm_procs + 88]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 11
    jmp winmm_lazy_dispatch
.globl winmm_stub_auxGetDevCapsA
winmm_stub_auxGetDevCapsA:
    mov rax, qword ptr [rip + g_winmm_procs + 96]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 12
    jmp winmm_lazy_dispatch
.globl winmm_stub_auxGetDevCapsW
winmm_stub_auxGetDevCapsW:
    mov rax, qword ptr [rip + g_winmm_procs + 104]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 13
    jmp winmm_lazy_dispatch
.globl winmm_stub_auxGetNumDevs
winmm_stub_auxGetNumDevs:
    mov rax, qword ptr [rip + g_winmm_procs + 112]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 14
    jmp winmm_lazy_dispatch
.globl winmm_stub_auxGetVolume
winmm_stub_auxGetVolume:
    mov rax, qword ptr [rip + g_winmm_procs + 120]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 15
    jmp winmm_lazy_dispatch
.globl winmm_stub_auxOutMessage
winmm_stub_auxOutMessage:
    mov rax, qword ptr [rip + g_winmm_procs + 128]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 16
    jmp winmm_lazy_dispatch
.globl winmm_stub_auxSetVolume
winmm_stub_auxSetVolume:
    mov rax, qword ptr [rip + g_winmm_procs + 136]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 17
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciDriverNotify
winmm_stub_mciDriverNotify:
    mov rax, qword ptr [rip + g_winmm_procs + 144]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 18
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciDriverYield
winmm_stub_mciDriverYield:
    mov rax, qword ptr [rip + g_winmm_procs + 152]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 19
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciFreeCommandResource
winmm_stub_mciFreeCommandResource:
    mov rax, qword ptr [rip + g_winmm_procs + 160]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 20
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciGetCreatorTask
winmm_stub_mciGetCreatorTask:
    mov rax, qword ptr [rip + g_winmm_procs + 168]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 21
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciGetDeviceIDA
winmm_stub_mciGetDeviceIDA:
    mov rax, qword ptr [rip + g_winmm_procs + 176]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 22
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciGetDeviceIDFromElementIDA
winmm_stub_mciGetDeviceIDFromElementIDA:
    mov rax, qword ptr [rip + g_winmm_procs + 184]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 23
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciGetDeviceIDFromElementIDW
winmm_stub_mciGetDeviceIDFromElementIDW:
    mov rax, qword ptr [rip + g_winmm_procs + 192]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 24
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciGetDeviceIDW
winmm_stub_mciGetDeviceIDW:
    mov rax, qword ptr [rip + g_winmm_procs + 200]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 25
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciGetDriverData
winmm_stub_mciGetDriverData:
    mov rax, qword ptr [rip + g_winmm_procs + 208]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 26
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciGetErrorStringA
winmm_stub_mciGetErrorStringA:
    mov rax, qword ptr [rip + g_winmm_procs + 216]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 27
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciGetErrorStringW
winmm_stub_mciGetErrorStringW:
    mov rax, qword ptr [rip + g_winmm_procs + 224]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 28
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciGetYieldProc
winmm_stub_mciGetYieldProc:
    mov rax, qword ptr [rip + g_winmm_procs + 232]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 29
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciLoadCommandResource
winmm_stub_mciLoadCommandResource:
    mov rax, qword ptr [rip + g_winmm_procs + 240]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 30
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciSendCommandA
winmm_stub_mciSendCommandA:
    mov rax, qword ptr [rip + g_winmm_procs + 248]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 31
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciSendCommandW
winmm_stub_mciSendCommandW:
    mov rax, qword ptr [rip + g_winmm_procs + 256]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 32
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciSendStringA
winmm_stub_mciSendStringA:
    mov rax, qword ptr [rip + g_winmm_procs + 264]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 33
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciSendStringW
winmm_stub_mciSendStringW:
    mov rax, qword ptr [rip + g_winmm_procs + 272]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 34
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciSetDriverData
winmm_stub_mciSetDriverData:
    mov rax, qword ptr [rip + g_winmm_procs + 280]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 35
    jmp winmm_lazy_dispatch
.globl winmm_stub_mciSetYieldProc
winmm_stub_mciSetYieldProc:
    mov rax, qword ptr [rip + g_winmm_procs + 288]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 36
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiConnect
winmm_stub_midiConnect:
    mov rax, qword ptr [rip + g_winmm_procs + 296]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 37
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiDisconnect
winmm_stub_midiDisconnect:
    mov rax, qword ptr [rip + g_winmm_procs + 304]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 38
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInAddBuffer
winmm_stub_midiInAddBuffer:
    mov rax, qword ptr [rip + g_winmm_procs + 312]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 39
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInClose
winmm_stub_midiInClose:
    mov rax, qword ptr [rip + g_winmm_procs + 320]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 40
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInGetDevCapsA
winmm_stub_midiInGetDevCapsA:
    mov rax, qword ptr [rip + g_winmm_procs + 328]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 41
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInGetDevCapsW
winmm_stub_midiInGetDevCapsW:
    mov rax, qword ptr [rip + g_winmm_procs + 336]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 42
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInGetErrorTextA
winmm_stub_midiInGetErrorTextA:
    mov rax, qword ptr [rip + g_winmm_procs + 344]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 43
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInGetErrorTextW
winmm_stub_midiInGetErrorTextW:
    mov rax, qword ptr [rip + g_winmm_procs + 352]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 44
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInGetID
winmm_stub_midiInGetID:
    mov rax, qword ptr [rip + g_winmm_procs + 360]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 45
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInGetNumDevs
winmm_stub_midiInGetNumDevs:
    mov rax, qword ptr [rip + g_winmm_procs + 368]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 46
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInMessage
winmm_stub_midiInMessage:
    mov rax, qword ptr [rip + g_winmm_procs + 376]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 47
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInOpen
winmm_stub_midiInOpen:
    mov rax, qword ptr [rip + g_winmm_procs + 384]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 48
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInPrepareHeader
winmm_stub_midiInPrepareHeader:
    mov rax, qword ptr [rip + g_winmm_procs + 392]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 49
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInReset
winmm_stub_midiInReset:
    mov rax, qword ptr [rip + g_winmm_procs + 400]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 50
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInStart
winmm_stub_midiInStart:
    mov rax, qword ptr [rip + g_winmm_procs + 408]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 51
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInStop
winmm_stub_midiInStop:
    mov rax, qword ptr [rip + g_winmm_procs + 416]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 52
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiInUnprepareHeader
winmm_stub_midiInUnprepareHeader:
    mov rax, qword ptr [rip + g_winmm_procs + 424]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 53
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutCacheDrumPatches
winmm_stub_midiOutCacheDrumPatches:
    mov rax, qword ptr [rip + g_winmm_procs + 432]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 54
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutCachePatches
winmm_stub_midiOutCachePatches:
    mov rax, qword ptr [rip + g_winmm_procs + 440]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 55
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutClose
winmm_stub_midiOutClose:
    mov rax, qword ptr [rip + g_winmm_procs + 448]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 56
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutGetDevCapsA
winmm_stub_midiOutGetDevCapsA:
    mov rax, qword ptr [rip + g_winmm_procs + 456]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 57
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutGetDevCapsW
winmm_stub_midiOutGetDevCapsW:
    mov rax, qword ptr [rip + g_winmm_procs + 464]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 58
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutGetErrorTextA
winmm_stub_midiOutGetErrorTextA:
    mov rax, qword ptr [rip + g_winmm_procs + 472]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 59
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutGetErrorTextW
winmm_stub_midiOutGetErrorTextW:
    mov rax, qword ptr [rip + g_winmm_procs + 480]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 60
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutGetID
winmm_stub_midiOutGetID:
    mov rax, qword ptr [rip + g_winmm_procs + 488]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 61
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutGetNumDevs
winmm_stub_midiOutGetNumDevs:
    mov rax, qword ptr [rip + g_winmm_procs + 496]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 62
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutGetVolume
winmm_stub_midiOutGetVolume:
    mov rax, qword ptr [rip + g_winmm_procs + 504]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 63
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutLongMsg
winmm_stub_midiOutLongMsg:
    mov rax, qword ptr [rip + g_winmm_procs + 512]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 64
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutMessage
winmm_stub_midiOutMessage:
    mov rax, qword ptr [rip + g_winmm_procs + 520]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 65
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutOpen
winmm_stub_midiOutOpen:
    mov rax, qword ptr [rip + g_winmm_procs + 528]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 66
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutPrepareHeader
winmm_stub_midiOutPrepareHeader:
    mov rax, qword ptr [rip + g_winmm_procs + 536]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 67
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutReset
winmm_stub_midiOutReset:
    mov rax, qword ptr [rip + g_winmm_procs + 544]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 68
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutSetVolume
winmm_stub_midiOutSetVolume:
    mov rax, qword ptr [rip + g_winmm_procs + 552]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 69
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutShortMsg
winmm_stub_midiOutShortMsg:
    mov rax, qword ptr [rip + g_winmm_procs + 560]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 70
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiOutUnprepareHeader
winmm_stub_midiOutUnprepareHeader:
    mov rax, qword ptr [rip + g_winmm_procs + 568]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 71
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiStreamClose
winmm_stub_midiStreamClose:
    mov rax, qword ptr [rip + g_winmm_procs + 576]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 72
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiStreamOpen
winmm_stub_midiStreamOpen:
    mov rax, qword ptr [rip + g_winmm_procs + 584]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 73
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiStreamOut
winmm_stub_midiStreamOut:
    mov rax, qword ptr [rip + g_winmm_procs + 592]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 74
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiStreamPause
winmm_stub_midiStreamPause:
    mov rax, qword ptr [rip + g_winmm_procs + 600]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 75
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiStreamPosition
winmm_stub_midiStreamPosition:
    mov rax, qword ptr [rip + g_winmm_procs + 608]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 76
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiStreamProperty
winmm_stub_midiStreamProperty:
    mov rax, qword ptr [rip + g_winmm_procs + 616]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 77
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiStreamRestart
winmm_stub_midiStreamRestart:
    mov rax, qword ptr [rip + g_winmm_procs + 624]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 78
    jmp winmm_lazy_dispatch
.globl winmm_stub_midiStreamStop
winmm_stub_midiStreamStop:
    mov rax, qword ptr [rip + g_winmm_procs + 632]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 79
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerClose
winmm_stub_mixerClose:
    mov rax, qword ptr [rip + g_winmm_procs + 640]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 80
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetControlDetailsA
winmm_stub_mixerGetControlDetailsA:
    mov rax, qword ptr [rip + g_winmm_procs + 648]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 81
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetControlDetailsW
winmm_stub_mixerGetControlDetailsW:
    mov rax, qword ptr [rip + g_winmm_procs + 656]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 82
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetDevCapsA
winmm_stub_mixerGetDevCapsA:
    mov rax, qword ptr [rip + g_winmm_procs + 664]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 83
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetDevCapsW
winmm_stub_mixerGetDevCapsW:
    mov rax, qword ptr [rip + g_winmm_procs + 672]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 84
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetID
winmm_stub_mixerGetID:
    mov rax, qword ptr [rip + g_winmm_procs + 680]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 85
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetLineControlsA
winmm_stub_mixerGetLineControlsA:
    mov rax, qword ptr [rip + g_winmm_procs + 688]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 86
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetLineControlsW
winmm_stub_mixerGetLineControlsW:
    mov rax, qword ptr [rip + g_winmm_procs + 696]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 87
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetLineInfoA
winmm_stub_mixerGetLineInfoA:
    mov rax, qword ptr [rip + g_winmm_procs + 704]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 88
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetLineInfoW
winmm_stub_mixerGetLineInfoW:
    mov rax, qword ptr [rip + g_winmm_procs + 712]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 89
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerGetNumDevs
winmm_stub_mixerGetNumDevs:
    mov rax, qword ptr [rip + g_winmm_procs + 720]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 90
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerMessage
winmm_stub_mixerMessage:
    mov rax, qword ptr [rip + g_winmm_procs + 728]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 91
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerOpen
winmm_stub_mixerOpen:
    mov rax, qword ptr [rip + g_winmm_procs + 736]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 92
    jmp winmm_lazy_dispatch
.globl winmm_stub_mixerSetControlDetails
winmm_stub_mixerSetControlDetails:
    mov rax, qword ptr [rip + g_winmm_procs + 744]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 93
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmDrvInstall
winmm_stub_mmDrvInstall:
    mov rax, qword ptr [rip + g_winmm_procs + 752]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 94
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmGetCurrentTask
winmm_stub_mmGetCurrentTask:
    mov rax, qword ptr [rip + g_winmm_procs + 760]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 95
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmTaskBlock
winmm_stub_mmTaskBlock:
    mov rax, qword ptr [rip + g_winmm_procs + 768]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 96
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmTaskCreate
winmm_stub_mmTaskCreate:
    mov rax, qword ptr [rip + g_winmm_procs + 776]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 97
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmTaskSignal
winmm_stub_mmTaskSignal:
    mov rax, qword ptr [rip + g_winmm_procs + 784]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 98
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmTaskYield
winmm_stub_mmTaskYield:
    mov rax, qword ptr [rip + g_winmm_procs + 792]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 99
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioAdvance
winmm_stub_mmioAdvance:
    mov rax, qword ptr [rip + g_winmm_procs + 800]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 100
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioAscend
winmm_stub_mmioAscend:
    mov rax, qword ptr [rip + g_winmm_procs + 808]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 101
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioClose
winmm_stub_mmioClose:
    mov rax, qword ptr [rip + g_winmm_procs + 816]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 102
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioCreateChunk
winmm_stub_mmioCreateChunk:
    mov rax, qword ptr [rip + g_winmm_procs + 824]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 103
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioDescend
winmm_stub_mmioDescend:
    mov rax, qword ptr [rip + g_winmm_procs + 832]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 104
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioFlush
winmm_stub_mmioFlush:
    mov rax, qword ptr [rip + g_winmm_procs + 840]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 105
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioGetInfo
winmm_stub_mmioGetInfo:
    mov rax, qword ptr [rip + g_winmm_procs + 848]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 106
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioInstallIOProcA
winmm_stub_mmioInstallIOProcA:
    mov rax, qword ptr [rip + g_winmm_procs + 856]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 107
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioInstallIOProcW
winmm_stub_mmioInstallIOProcW:
    mov rax, qword ptr [rip + g_winmm_procs + 864]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 108
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioOpenA
winmm_stub_mmioOpenA:
    mov rax, qword ptr [rip + g_winmm_procs + 872]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 109
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioOpenW
winmm_stub_mmioOpenW:
    mov rax, qword ptr [rip + g_winmm_procs + 880]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 110
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioRead
winmm_stub_mmioRead:
    mov rax, qword ptr [rip + g_winmm_procs + 888]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 111
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioRenameA
winmm_stub_mmioRenameA:
    mov rax, qword ptr [rip + g_winmm_procs + 896]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 112
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioRenameW
winmm_stub_mmioRenameW:
    mov rax, qword ptr [rip + g_winmm_procs + 904]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 113
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioSeek
winmm_stub_mmioSeek:
    mov rax, qword ptr [rip + g_winmm_procs + 912]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 114
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioSendMessage
winmm_stub_mmioSendMessage:
    mov rax, qword ptr [rip + g_winmm_procs + 920]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 115
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioSetBuffer
winmm_stub_mmioSetBuffer:
    mov rax, qword ptr [rip + g_winmm_procs + 928]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 116
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioSetInfo
winmm_stub_mmioSetInfo:
    mov rax, qword ptr [rip + g_winmm_procs + 936]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 117
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioStringToFOURCCA
winmm_stub_mmioStringToFOURCCA:
    mov rax, qword ptr [rip + g_winmm_procs + 944]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 118
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioStringToFOURCCW
winmm_stub_mmioStringToFOURCCW:
    mov rax, qword ptr [rip + g_winmm_procs + 952]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 119
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmioWrite
winmm_stub_mmioWrite:
    mov rax, qword ptr [rip + g_winmm_procs + 960]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 120
    jmp winmm_lazy_dispatch
.globl winmm_stub_mmsystemGetVersion
winmm_stub_mmsystemGetVersion:
    mov rax, qword ptr [rip + g_winmm_procs + 968]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 121
    jmp winmm_lazy_dispatch
.globl winmm_stub_sndPlaySoundA
winmm_stub_sndPlaySoundA:
    mov rax, qword ptr [rip + g_winmm_procs + 976]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 122
    jmp winmm_lazy_dispatch
.globl winmm_stub_sndPlaySoundW
winmm_stub_sndPlaySoundW:
    mov rax, qword ptr [rip + g_winmm_procs + 984]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 123
    jmp winmm_lazy_dispatch
.globl winmm_stub_timeBeginPeriod
winmm_stub_timeBeginPeriod:
    mov rax, qword ptr [rip + g_winmm_procs + 992]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 124
    jmp winmm_lazy_dispatch
.globl winmm_stub_timeEndPeriod
winmm_stub_timeEndPeriod:
    mov rax, qword ptr [rip + g_winmm_procs + 1000]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 125
    jmp winmm_lazy_dispatch
.globl winmm_stub_timeGetDevCaps
winmm_stub_timeGetDevCaps:
    mov rax, qword ptr [rip + g_winmm_procs + 1008]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 126
    jmp winmm_lazy_dispatch
.globl winmm_stub_timeGetSystemTime
winmm_stub_timeGetSystemTime:
    mov rax, qword ptr [rip + g_winmm_procs + 1016]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 127
    jmp winmm_lazy_dispatch
.globl winmm_stub_timeGetTime
winmm_stub_timeGetTime:
    mov rax, qword ptr [rip + g_winmm_procs + 1024]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 128
    jmp winmm_lazy_dispatch
.globl winmm_stub_timeKillEvent
winmm_stub_timeKillEvent:
    mov rax, qword ptr [rip + g_winmm_procs + 1032]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 129
    jmp winmm_lazy_dispatch
.globl winmm_stub_timeSetEvent
winmm_stub_timeSetEvent:
    mov rax, qword ptr [rip + g_winmm_procs + 1040]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 130
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInAddBuffer
winmm_stub_waveInAddBuffer:
    mov rax, qword ptr [rip + g_winmm_procs + 1048]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 131
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInClose
winmm_stub_waveInClose:
    mov rax, qword ptr [rip + g_winmm_procs + 1056]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 132
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInGetDevCapsA
winmm_stub_waveInGetDevCapsA:
    mov rax, qword ptr [rip + g_winmm_procs + 1064]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 133
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInGetDevCapsW
winmm_stub_waveInGetDevCapsW:
    mov rax, qword ptr [rip + g_winmm_procs + 1072]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 134
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInGetErrorTextA
winmm_stub_waveInGetErrorTextA:
    mov rax, qword ptr [rip + g_winmm_procs + 1080]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 135
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInGetErrorTextW
winmm_stub_waveInGetErrorTextW:
    mov rax, qword ptr [rip + g_winmm_procs + 1088]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 136
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInGetID
winmm_stub_waveInGetID:
    mov rax, qword ptr [rip + g_winmm_procs + 1096]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 137
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInGetNumDevs
winmm_stub_waveInGetNumDevs:
    mov rax, qword ptr [rip + g_winmm_procs + 1104]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 138
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInGetPosition
winmm_stub_waveInGetPosition:
    mov rax, qword ptr [rip + g_winmm_procs + 1112]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 139
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInMessage
winmm_stub_waveInMessage:
    mov rax, qword ptr [rip + g_winmm_procs + 1120]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 140
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInOpen
winmm_stub_waveInOpen:
    mov rax, qword ptr [rip + g_winmm_procs + 1128]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 141
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInPrepareHeader
winmm_stub_waveInPrepareHeader:
    mov rax, qword ptr [rip + g_winmm_procs + 1136]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 142
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInReset
winmm_stub_waveInReset:
    mov rax, qword ptr [rip + g_winmm_procs + 1144]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 143
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInStart
winmm_stub_waveInStart:
    mov rax, qword ptr [rip + g_winmm_procs + 1152]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 144
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInStop
winmm_stub_waveInStop:
    mov rax, qword ptr [rip + g_winmm_procs + 1160]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 145
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveInUnprepareHeader
winmm_stub_waveInUnprepareHeader:
    mov rax, qword ptr [rip + g_winmm_procs + 1168]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 146
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutBreakLoop
winmm_stub_waveOutBreakLoop:
    mov rax, qword ptr [rip + g_winmm_procs + 1176]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 147
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutClose
winmm_stub_waveOutClose:
    mov rax, qword ptr [rip + g_winmm_procs + 1184]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 148
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetDevCapsA
winmm_stub_waveOutGetDevCapsA:
    mov rax, qword ptr [rip + g_winmm_procs + 1192]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 149
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetDevCapsW
winmm_stub_waveOutGetDevCapsW:
    mov rax, qword ptr [rip + g_winmm_procs + 1200]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 150
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetErrorTextA
winmm_stub_waveOutGetErrorTextA:
    mov rax, qword ptr [rip + g_winmm_procs + 1208]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 151
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetErrorTextW
winmm_stub_waveOutGetErrorTextW:
    mov rax, qword ptr [rip + g_winmm_procs + 1216]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 152
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetID
winmm_stub_waveOutGetID:
    mov rax, qword ptr [rip + g_winmm_procs + 1224]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 153
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetNumDevs
winmm_stub_waveOutGetNumDevs:
    mov rax, qword ptr [rip + g_winmm_procs + 1232]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 154
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetPitch
winmm_stub_waveOutGetPitch:
    mov rax, qword ptr [rip + g_winmm_procs + 1240]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 155
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetPlaybackRate
winmm_stub_waveOutGetPlaybackRate:
    mov rax, qword ptr [rip + g_winmm_procs + 1248]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 156
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetPosition
winmm_stub_waveOutGetPosition:
    mov rax, qword ptr [rip + g_winmm_procs + 1256]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 157
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutGetVolume
winmm_stub_waveOutGetVolume:
    mov rax, qword ptr [rip + g_winmm_procs + 1264]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 158
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutMessage
winmm_stub_waveOutMessage:
    mov rax, qword ptr [rip + g_winmm_procs + 1272]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 159
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutOpen
winmm_stub_waveOutOpen:
    mov rax, qword ptr [rip + g_winmm_procs + 1280]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 160
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutPause
winmm_stub_waveOutPause:
    mov rax, qword ptr [rip + g_winmm_procs + 1288]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 161
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutPrepareHeader
winmm_stub_waveOutPrepareHeader:
    mov rax, qword ptr [rip + g_winmm_procs + 1296]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 162
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutReset
winmm_stub_waveOutReset:
    mov rax, qword ptr [rip + g_winmm_procs + 1304]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 163
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutRestart
winmm_stub_waveOutRestart:
    mov rax, qword ptr [rip + g_winmm_procs + 1312]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 164
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutSetPitch
winmm_stub_waveOutSetPitch:
    mov rax, qword ptr [rip + g_winmm_procs + 1320]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 165
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutSetPlaybackRate
winmm_stub_waveOutSetPlaybackRate:
    mov rax, qword ptr [rip + g_winmm_procs + 1328]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 166
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutSetVolume
winmm_stub_waveOutSetVolume:
    mov rax, qword ptr [rip + g_winmm_procs + 1336]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 167
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutUnprepareHeader
winmm_stub_waveOutUnprepareHeader:
    mov rax, qword ptr [rip + g_winmm_procs + 1344]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 168
    jmp winmm_lazy_dispatch
.globl winmm_stub_waveOutWrite
winmm_stub_waveOutWrite:
    mov rax, qword ptr [rip + g_winmm_procs + 1352]
    test rax, rax
    jz 1f
    jmp rax
1:
    mov r10d, 169
    jmp winmm_lazy_dispatch
