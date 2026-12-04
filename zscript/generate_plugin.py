# -*- coding: utf-8 -*-
"""
Generates the ZScript of the ZBrush plugin "学习指南" (ZBGuide) for ZBrush 2025 and 2022.

ZScript drops non-ASCII literals, so the .txt is pure ASCII and Chinese text is built
at run time with [StrFromAsc, utf8-byte] (same technique as ZHairGen).

How it works
- A switch turns the guide on/off (state kept in C:/ZBGuide/state.txt).
- When on, the button "查看说明" gets the user's hotkey (C:/ZBGuide/hotkey.txt, default Shift+Q = 369).
  Pressing the hotkey while hovering any interface item runs the button: a [Sleep]
  waiting for key-up / mouse-move (events 32+2; modifier-up 128 wakes without an item; a timer wake does not
  fire inside a button, and the key may already be up when the Sleep starts) returns
  the ID of the window under the mouse, [IGetTitle,id,1]
  gives its full English path, which is written to C:/ZBGuide/q.txt.
- C:/ZBGuide/ZBGuide.exe (resident, started on demand) shows the tooltip.
- When off, the hotkey is removed from the button, so the key is free again.
- ZBrush re-runs the whole script whenever a plugin button is pressed, so nothing at
  load time may be slow or have side effects (no ShellExecute at load).
- Plugin hotkeys with F-keys (code 80+) did not fire in tests; letters + modifiers do.
- The button's real ZBrush hotkey is the internal Ctrl+Alt+Shift+K (1899): a Chinese IME eats plain
  letter keys, Ctrl combos pass through it. ZBGuide.exe's keyboard hook turns the user's hotkey
  (hotkey.txt, default Shift+Q) into Ctrl+Alt+Shift+K while ZBrush is in front.

Run:    python zscript/generate_plugin.py
Output: build/2025/zz_ZBGuide.txt, build/2022/zz_ZBGuide.txt
"""
import os

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
BASE = "C:/ZBGuide/"

TEXT = {
    "L_PAL":  "学习指南",
    "L_SW":   "启用学习指南",
    "L_SHOW": "查看说明",
    "L_KEY":  "设置快捷键",
    "L_HELP": "使用说明",
    "T_SW":   "开启后：鼠标停在任意按钮上按快捷键（默认 Shift+Q），弹出详细的中文说明。关闭后快捷键还给 ZBrush。",
    "T_SHOW": "这个按钮带着学习指南的快捷键。不用点它：鼠标停在想了解的按钮上，按快捷键即可。",
    "T_KEY":  "打开快捷键设置窗口：按下想用的组合键，自动检查是否和 ZBrush 已有快捷键冲突。",
    "T_HELP": "打开学习指南的使用说明。",
    "M_NOEXE": "找不到 C:/ZBGuide/ZBGuide.exe，请重新运行学习指南的 install.bat。",
    "M_KEYSET": "学习指南快捷键：",
    "M_ON":   "学习指南已开启。鼠标停在按钮上，按快捷键查看说明。快捷键：",
    "M_OFF":  "学习指南已关闭，快捷键已还给 ZBrush。",
}


def strmerge_chain(var, text):
    """Chinese text -> lines [VarSet,var,[StrMerge,...]] with <= 10 args per StrMerge."""
    bs = list(text.encode("utf-8"))
    assert len(bs) < 250, (var, len(bs))
    lines = []
    i = 0
    first = True
    while i < len(bs) or first:
        if first:
            chunk = bs[i:i + 10]
            i += 10
            parts = ",".join("[StrFromAsc,%d]" % b for b in chunk)
            lines.append("[VarSet,%s,[StrMerge,%s]]" % (var, parts if parts else '""'))
            first = False
        else:
            chunk = bs[i:i + 9]
            i += 9
            parts = ",".join("[StrFromAsc,%d]" % b for b in chunk)
            lines.append("[VarSet,%s,[StrMerge,#%s,%s]]" % (var, var, parts))
    return lines


BODY = r"""
// ---------------------------------------------------------------- helpers
// small text file -> ZGTXT (first line, max 255 bytes)
[RoutineDef,ZGReadTxt,
  [VarSet,ZGTXT,""]
  [If,[FileExists,#ZGFILE],
    [MemDelete,ZGMR]
    [MemCreateFromFile,ZGMR,#ZGFILE]
    [MemReadString,ZGMR,ZGTXT,0,1]
    [MemDelete,ZGMR]
  ]
]

// ZGTXT -> ZGNUM (non-negative integer)
[RoutineDef,ZGParse,
  [VarSet,ZGNUM,0]
  [VarSet,ZGLEN,[StrLength,#ZGTXT]]
  [VarSet,ZGCI,0]
  [Loop,ZGLEN,
    [VarSet,ZGCH,[StrFind,[StrExtract,#ZGTXT,ZGCI,ZGCI],"0123456789"]]
    [If,(ZGCH>=0),[VarSet,ZGNUM,((ZGNUM*10)+ZGCH)]]
    [VarInc,ZGCI]
  ]
]

// ZGTXT -> file ZGFILE
[RoutineDef,ZGWriteTxt,
  [MemDelete,ZGMW]
  [MemCreate,ZGMW,([StrLength,#ZGTXT]+8),0]
  [VarSet,ZGOFF,[MemWriteString,ZGMW,#ZGTXT,0,0]]
  [MemResize,ZGMW,ZGOFF]
  [MemSaveToFile,ZGMW,#ZGFILE,1]
  [MemDelete,ZGMW]
]

[RoutineDef,ZGRun,
  // ZGARG = "start" / "stop" / "settings" / "manual"
  [If,[FileExists,[StrMerge,#ZGBASE,"ZBGuide.exe"]],
    [ShellExecute,[StrMerge,#ZGBASE,"ZBGuide.exe ",#ZGARG]]
  ,
    [Note,#M_NOEXE,,0,0x1f1f1f,,520]
  ]
]

[RoutineDef,ZGLoadKey,
  [VarSet,ZGFILE,[StrMerge,#ZGBASE,"hotkey.txt"]]
  [RoutineCall,ZGReadTxt]
  [RoutineCall,ZGParse]
  [If,(ZGNUM>0),[VarSet,ZGCODE,ZGNUM],[VarSet,ZGCODE,369]]
  [VarSet,ZGFILE,[StrMerge,#ZGBASE,"hotkey_name.txt"]]
  [RoutineCall,ZGReadTxt]
  [If,([StrLength,#ZGTXT]>0),[VarSet,ZGKNAME,#ZGTXT],[VarSet,ZGKNAME,"Shift+Q"]]
]

[RoutineDef,ZGApplyKey,
  [If,ZGON,
    [ISetHotkey,#ZGBTN,1899]
  ,
    [ISetHotkey,#ZGBTN,0]
  ]
]

[RoutineDef,ZGSaveState,
  [VarSet,ZGFILE,[StrMerge,#ZGBASE,"state.txt"]]
  [If,ZGON,[VarSet,ZGTXT,"1"],[VarSet,ZGTXT,"0"]]
  [RoutineCall,ZGWriteTxt]
]

// write the hovered item's path for ZBGuide.exe
[RoutineDef,ZGQuery,
  [If,ZGON,
    [VarSet,ZGPATH,""]
    [If,(ZGWID>0),
      [If,[IExists,ZGWID],[VarSet,ZGPATH,[IGetTitle,ZGWID,1]]]
    ]
    // a wake without an interface item (e.g. no window under the mouse): wait for the next event
    [If,(([StrLength,#ZGPATH]=0)&&(ZGTRY<2)),
      [VarInc,ZGTRY][SleepAgain]
    ]
    [If,([StrLength,#ZGPATH]=0),[VarSet,ZGPATH,"Unknown"]]
    [VarInc,ZGSEQ]
    [VarSet,ZGTXT,[StrMerge,ZGSEQ,[StrFromAsc,10],#ZGPATH,[StrFromAsc,10]]]
    [VarSet,ZGFILE,[StrMerge,#ZGBASE,"q.txt"]]
    [RoutineCall,ZGWriteTxt]
    [If,[FileExists,[StrMerge,#ZGBASE,"alive.flag"]],
      [VarSet,ZGNUM,0]
    ,
      [VarSet,ZGARG,"start"][RoutineCall,ZGRun]
    ]
    __KICK__
  ]
]
"""

KICK = r"""// ZBrush 2025+: in the ZScript context a plugin gets at startup, the button runs once and then
    // never again ("works only once"); after ZBrush has run another ZScript and reloads this plugin
    // for the next press, it works every time. Loading an empty script ends this context, so every
    // press starts from a fresh one. One file per ZBrush version: ZBrush compiles it to a .zsc next
    // to it, and an older ZBrush stops with a modal "VERSION NUMBER ERROR" on a newer one's .zsc.
    [VarSet,ZGFILE,[StrMerge,#ZGBASE,"kick_",[ZBrushInfo,0],".txt"]]
    [If,[FileExists,#ZGFILE],,
      [VarSet,ZGTXT,[StrMerge,[StrFromAsc,91],"VarDef",[StrFromAsc,44],"ZGKICK",[StrFromAsc,44],"0",[StrFromAsc,93]]][RoutineCall,ZGWriteTxt]
    ]
    [If,[FileExists,#ZGFILE],
      [FileNameSetNext,#ZGFILE][IPress,"ZScript:Load"]
    ]"""

# file name: sorts after every other plugin (e.g. ZCY), whose startup hotkey table would otherwise
# replace this plugin's hotkey binding
FILE = "zz_ZBGuide.txt"


def build(ver):
    out = []
    w = out.append
    w("// ZBGuide (Learning Guide) - hover an interface item and press the hotkey to see a detailed Chinese explanation.")
    w("// GENERATED by zscript/generate_plugin.py - edit the generator, not this file.")
    w("// Pure ASCII; Chinese text is built with StrFromAsc at run time.")
    w("[IConfig,%s]" % ver)
    for n in ["ZGON", "ZGTRY", "ZGCODE", "ZGNUM", "ZGLEN", "ZGCI", "ZGCH", "ZGOFF", "ZGSEQ", "ZGWID", "ZGEV"]:
        w("[VarDef,%s,0]" % n)
    for n in ["ZGBASE", "ZGTXT", "ZGFILE", "ZGARG", "ZGPATH", "ZGKNAME", "ZGPAL", "ZGSW", "ZGBTN",
              "ZGBKEY", "ZGBHELP"] + list(TEXT.keys()):
        w('[VarDef,%s,""]' % n)
    w('[VarSet,ZGBASE,"%s"]' % BASE)
    for k, v in TEXT.items():
        out.extend(strmerge_chain(k, v))
    w(BODY.replace("__KICK__", KICK if ver == "2025" else "// (2022 build: no context kick - in 2022 Edit mode it stops the hotkey after one use)"))
    w('[VarSet,ZGPAL,[StrMerge,"ZPlugin:",#L_PAL]]')
    w('[VarSet,ZGSW,[StrMerge,#ZGPAL,":",#L_SW]]')
    w('[VarSet,ZGBTN,[StrMerge,#ZGPAL,":",#L_SHOW]]')
    w('[VarSet,ZGBKEY,[StrMerge,#ZGPAL,":",#L_KEY]]')
    w('[VarSet,ZGBHELP,[StrMerge,#ZGPAL,":",#L_HELP]]')
    # state at load: on unless state.txt says 0
    w('[VarSet,ZGON,1]')
    w('[VarSet,ZGFILE,[StrMerge,#ZGBASE,"state.txt"]]')
    w('[RoutineCall,ZGReadTxt]')
    w('[If,([StrLength,#ZGTXT]>0),[RoutineCall,ZGParse][VarSet,ZGON,ZGNUM]]')
    w('[RoutineCall,ZGLoadKey]')
    w("[ISubPalette,#ZGPAL]")
    # on/off switch
    w("[ISwitch,#ZGSW,ZGON,#T_SW,")
    w("  [VarSet,ZGON,1][RoutineCall,ZGSaveState][RoutineCall,ZGLoadKey][RoutineCall,ZGApplyKey]")
    w('  [VarSet,ZGARG,"start"][RoutineCall,ZGRun]')
    w("  [NoteBar,[StrMerge,#M_ON,#ZGKNAME],0]")
    w(",")
    w("  [VarSet,ZGON,0][RoutineCall,ZGSaveState][RoutineCall,ZGApplyKey]")
    w('  [VarSet,ZGARG,"stop"][RoutineCall,ZGRun]')
    w("  [NoteBar,#M_OFF,0]")
    w(",,1,]")
    # the hotkey button: hover + hotkey -> Sleep wakes with the window under the mouse
    w("[IButton,#ZGBTN,#T_SHOW,")
    w("  [If,ZGON,")
    w("    [VarSet,ZGTRY,0][Sleep,1,[RoutineCall,ZGQuery],34,ZGEV,ZGWID]")
    w("  ]")
    w(",,0.5,,,]")
    w("[IButton,#ZGBKEY,#T_KEY,")
    w('  [VarSet,ZGARG,"settings"][RoutineCall,ZGRun]')
    w("  [RoutineCall,ZGLoadKey][RoutineCall,ZGApplyKey]")
    w("  [NoteBar,[StrMerge,#M_KEYSET,#ZGKNAME],0]")
    w(",,0.5,,,]")
    w("[IButton,#ZGBHELP,#T_HELP,")
    w('  [VarSet,ZGARG,"manual"][RoutineCall,ZGRun]')
    w(",,1,,,]")
    w("[RoutineCall,ZGApplyKey]")
    # the helper owns an IME-proof keyboard hook, so it must already run before the first press
    w('[If,ZGON,[If,[FileExists,[StrMerge,#ZGBASE,"alive.flag"]],[VarSet,ZGNUM,0],[VarSet,ZGARG,"start"][RoutineCall,ZGRun]]]')
    return "\r\n".join(out) + "\r\n"


def main():
    for ver in ("2025", "2022"):
        d = os.path.join(ROOT, "build", ver)
        os.makedirs(d, exist_ok=True)
        src = build(ver)
        src.encode("ascii")
        with open(os.path.join(d, FILE), "w", encoding="ascii", newline="") as f:
            f.write(src)
        print("wrote", os.path.join(d, FILE), len(src), "bytes")


if __name__ == "__main__":
    main()
