#Requires AutoHotkey v2.0
#SingleInstance Force
; ==========================================================
;   DUM MUS  –  Stupid Hackathon 2026
; ----------------------------------------------------------
;   Muspekaren sitter fast. Du styr den så här:
;     Högerklick      -> pekaren 3 px NER
;     Vänsterklick    -> pekaren 3 px UPP
;     Scroll ner      -> pekaren 3 px HÖGER
;     Scroll upp      -> pekaren 3 px VÄNSTER
;     Mittenklick     -> inverterar allt ovan
;     Rör på musen    -> programmet KLICKAR där pekaren står
;
;   NÖDSTOPP:  Ctrl + Esc   (avslutar skriptet)
;   PAUS:      Ctrl + Alt + P  (av/på)
; ==========================================================

CoordMode "Mouse", "Screen"
SetDefaultMouseSpeed 0

STEG          := 3      ; pixlar per knapptryck / scrollsteg
KLICK_PAUS_MS := 400    ; minsta tid mellan "rör-på-musen"-klick
KOLL_MS       := 10     ; hur ofta vi kollar om musen rörts

global inverterad := false
global pausad     := false
global senasteKlick := 0

; Pekaren låses där den står när skriptet startar
MouseGetPos &fastX, &fastY
global fastX, fastY

TrayTip "Dum mus är igång!", "Ctrl+Esc = nödstopp", 1
SetTimer VaktaPekaren, KOLL_MS

; ---------- Knapparna ----------
#HotIf !pausad
LButton::   Flytta(0, inverterad ?  STEG : -STEG)   ; upp (eller ner)
RButton::   Flytta(0, inverterad ? -STEG :  STEG)   ; ner (eller upp)
WheelDown:: Flytta(inverterad ? -STEG :  STEG, 0)   ; höger (eller vänster)
WheelUp::   Flytta(inverterad ?  STEG : -STEG, 0)   ; vänster (eller höger)
MButton:: {
    global inverterad := !inverterad
    ToolTip inverterad ? "🔄 INVERTERAT!" : "✅ Normalt läge"
    SetTimer () => ToolTip(), -1000
}
; Blockera även musens sidoknappar så inget annat funkar
XButton1::return
XButton2::return
#HotIf

^Esc::ExitApp
^!p:: {
    global pausad := !pausad
    if pausad {
        SetTimer VaktaPekaren, 0
        ToolTip "⏸ Pausad"
    } else {
        global fastX, fastY
        MouseGetPos &fastX, &fastY
        SetTimer VaktaPekaren, KOLL_MS
        ToolTip "▶ Igång igen"
    }
    SetTimer () => ToolTip(), -1000
}

; ---------- Funktioner ----------
Flytta(dx, dy) {
    global fastX, fastY
    fastX := Clamp(fastX + dx, SysGet(76), SysGet(76) + SysGet(78) - 1)
    fastY := Clamp(fastY + dy, SysGet(77), SysGet(77) + SysGet(79) - 1)
    MouseMove fastX, fastY, 0
}

VaktaPekaren() {
    global fastX, fastY, senasteKlick
    MouseGetPos &x, &y
    if (x = fastX && y = fastY)
        return
    ; Användaren rörde på musen -> tillbaka till fasta punkten och KLICKA!
    MouseMove fastX, fastY, 0
    if (A_TickCount - senasteKlick > KLICK_PAUS_MS) {
        senasteKlick := A_TickCount
        Click fastX, fastY   ; skriptets egna klick triggar inte hotkeys ovan
    }
}

Clamp(v, lo, hi) => v < lo ? lo : v > hi ? hi : v
