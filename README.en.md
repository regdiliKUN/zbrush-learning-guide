[简体中文](README.md) | **English** | [日本語](README.ja.md)

# ZBrush Learning Guide (ZBGuide)

> Hover over any ZBrush button and press **Shift+Q** to pop up an easy-to-understand explanation.

> **Note:** the built-in knowledge base is currently written in **Chinese**. The plugin works with both the English and Chinese ZBrush UI, and the knowledge base is plain text, so translations are welcome (see "Contributing").

ZBrush's own button tooltips are usually a single line, such as "Move the edited object", which still doesn't tell a beginner what it does, when to use it or what the pitfalls are. This plugin ships with a knowledge base: what each feature does, common usage, caveats and shortcuts — just hover to see it.

![Explanation of the Move button](docs/images/Transform_Move_Edit.png)

| | |
|---|---|
| ![DynaMesh](docs/images/Tool_Geometry_DynaMesh.png) | ![ZRemesher](docs/images/Tool_Geometry_ZRemesher.png) |
| ![Extract](docs/images/Tool_SubTool_Extract.png) | ![Mask By Cavity](docs/images/Tool_Masking_Mask_By_Cavity.png) |

> If you find it useful, please give it a ⭐ Star!

## Features

- **Hover + hotkey**: hover over a button, slider or brush icon and press Shift+Q; an explanation window pops up next to it. Move the mouse away, click or press Esc to close. It doesn't steal ZBrush's focus.
- **About 760 explanations**: covering SubTools, geometry editing (DynaMesh, ZRemesher, Dynamic Subdivision, Panel Loops, Crease), masking, polygroups, deformation, UV/texture baking, transform, draw, brushes and strokes, Alpha, materials, rendering (BPR), preferences and common ZPlugins. Of about 3,000 UI elements in ZBrush 2022, about 1,250 have a dedicated explanation; the rest show the introduction of the palette they belong to.
- **Works with any UI language**: elements are identified by ZBrush's internal English button path, independent of the interface language.
- **Works with a Chinese IME active**: when an IME is in Chinese mode it swallows letter keys, so the plugin catches the hotkey with a low-level keyboard hook before the IME; no need to switch input methods.
- **Can be switched off**: ZPlugin › 学习指南 (Learning Guide) › Enable. When off, the hotkey goes back to ZBrush.
- **Customisable hotkey**: press a key combination in the "Set Hotkey" window; it automatically checks for conflicts with ZBrush's built-in shortcuts and ones you saved.
- **Editable knowledge base**: explanations are plain text files and take effect as soon as you save them; the format is described in [`kb/00_格式说明.txt`](kb/00_格式说明.txt).

Supports **ZBrush 2022 / 2024 / 2025 / 2026 (Windows)**. No Python or other runtimes needed (the .NET Framework 4 it uses is built into Windows 10/11).

## Installation

1. Download the latest `ZBGuide-*.zip` from [Releases](../../releases) and unzip it (or clone this repository; the tooltip program is compiled automatically during install).
2. **Close ZBrush** and double-click `install.bat`. It installs the program and knowledge base to `C:\ZBGuide` and puts the plugin into `ZStartup\ZPlugs64` of every ZBrush it finds (`ZData\ZPlugs64` for ZBrush 2026). If none is found, drag the ZBrush install folder onto `install.bat` and run it again.
3. Once per ZBrush version: open ZBrush → **ZScript › Load** → choose `ZStartup\ZPlugs64\zz_ZBGuide.txt` (`ZData\ZPlugs64\zz_ZBGuide.txt` for ZBrush 2026). After that it loads automatically every time ZBrush starts. If you are upgrading from an older version you can skip this step; it updates itself at the next ZBrush start.

Uninstall: double-click `uninstall.bat`, then delete `C:\ZBGuide` if you like.

## Known limitations

- While ZBrush is in front, Shift+Q is taken by the plugin (for example you can't type a capital Q in ZBrush text fields); change it in "Set Hotkey".
- The hotkey can't include Ctrl: hovering with Ctrl held makes ZBrush show its own tooltip, which eats the key. F function keys are not supported either.
- Palette titles (such as "SubTool") are not identifiable UI elements themselves; pressing the hotkey there says "no identifiable button here".
- The explanations were written by the author from experience and may contain inaccuracies; Issues and PRs with corrections are welcome.

## How it works

```
You press Shift+Q
  └─ ZBGuide.exe (resident, low-level keyboard hook) catches the key before the IME
     and sends the internal combination the plugin button is really bound to: Ctrl+Alt+Shift+K
       └─ The ZScript plugin button fires → [Sleep] waits for key-up / mouse-move events
          → the event brings back "the ID of the UI element under the mouse" → [IGetTitle,id,1] gives the English path
          → written to C:\ZBGuide\q.txt
            └─ ZBGuide.exe looks it up in the knowledge base and draws the explanation window next to the mouse
```

ZScript details discovered during development (Sleep events, hotkey encoding, button re-runs, IME, etc.) are recorded in [`docs/开发笔记.md`](docs/开发笔记.md) (Chinese).

## Layout

| Path | Contents |
|---|---|
| `zscript/generate_plugin.py` | Generates the ZScript plugin (pure ASCII; Chinese assembled at run time with StrFromAsc) |
| `build/2025`, `build/2022` | Generated plugin `zz_ZBGuide.txt` |
| `helper/ZBGuide.cs` | Tooltip program (C#, compiled by `build_helper.bat` with the system csc) |
| `helper/default_hotkeys.txt` | ZBrush default shortcut table, used for conflict checks |
| `kb/` | Knowledge base (Chinese) |
| `docs/manual.html` | User guide |
| `data/`, `tools/coverage.py` | ZBrush 2022 UI element list and knowledge-base coverage statistics |
| `extras/bevelpro_zh/` | Bonus tool: shows a Chinese UI for the BevelPro plugin in ZBrush 2025 |

## Contributing

Additions and corrections are welcome: edit `kb/*.txt` following the format in [`kb/00_格式说明.txt`](kb/00_格式说明.txt) and open a PR. Translations of the knowledge base into other languages are also welcome.

## License

[AGPL-3.0](LICENSE). ZBrush is a trademark of Maxon; this project is not affiliated with Maxon.
