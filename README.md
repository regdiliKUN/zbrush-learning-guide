**简体中文** | [English](README.en.md) | [日本語](README.ja.md)

# ZBrush 学习指南（ZBGuide）

> 鼠标停在 ZBrush 任意按钮上，按 **Shift+Q**，弹出一段看得懂的中文说明。

ZBrush 自带的按钮提示通常只有一句话，比如「移动经过编辑的对象」，新手看了还是不知道它是干什么的、什么时候用、有什么坑。这个插件内置了一份中文知识库：功能是做什么的、常见用法、注意事项、快捷键，悬停即看。

![移动按钮的说明](docs/images/Transform_Move_Edit.png)

| | |
|---|---|
| ![DynaMesh](docs/images/Tool_Geometry_DynaMesh.png) | ![ZRemesher](docs/images/Tool_Geometry_ZRemesher.png) |
| ![提取](docs/images/Tool_SubTool_Extract.png) | ![按凹陷遮罩](docs/images/Tool_Masking_Mask_By_Cavity.png) |

<!-- GIF 占位 / GIF placeholder：录好后放到 docs/demo.gif，删掉下一行首尾的注释符号即可显示 -->
<!-- <p align="center"><img src="docs/demo.gif" width="720" alt="demo"></p> -->

> 觉得好用的话，点个 ⭐ Star 支持一下 · If you find it useful, please give it a ⭐ Star!

## 功能

- **悬停 + 快捷键**：鼠标停在按钮、滑条、笔刷图标上按 Shift+Q，旁边弹出说明窗口；移开鼠标、点击或按 Esc 关闭。不抢 ZBrush 的焦点。
- **约 760 条中文说明**：覆盖子工具、几何体编辑（DynaMesh、ZRemesher、动态细分、面板环、折边）、遮罩、多边形组、变形、UV/贴图烘焙、变换、绘制、笔刷与笔触、Alpha、材质、渲染（BPR）、首选项和常用 Z插件。ZBrush 2022 全部约 3000 个界面元素中，约 1250 个有专门说明，其余显示所在面板的介绍。
- **中英文界面通用**：按 ZBrush 内部的英文按钮路径识别，和界面语言无关。
- **中文输入法下也能用**：输入法处于中文状态时字母键会被输入法拦截，插件用低级键盘钩子在输入法之前接住快捷键，不需要切换输入法。
- **可开关**：Z插件 › 学习指南 › 启用学习指南。关闭后快捷键还给 ZBrush。
- **可改快捷键**：「设置快捷键」窗口直接按组合键，自动检查是否和 ZBrush 自带快捷键、你保存过的快捷键冲突。
- **知识库可自己改**：说明是普通文本文件，改完立即生效，格式见 [`kb/00_格式说明.txt`](kb/00_格式说明.txt)。

支持 **ZBrush 2022 / 2024 / 2025 / 2026（Windows）**。不需要 Python 或其他运行库（用到的 .NET Framework 4 是 Windows 10/11 自带的）。

## 安装

1. 到 [Releases](../../releases) 下载最新的 `ZBGuide-*.zip` 并解压（或者克隆本仓库，安装时会自动编译提示窗程序）。
2. **关闭 ZBrush**，双击 `install.bat`。它会把程序和知识库装到 `C:\ZBGuide`，并把插件放进自动找到的每个 ZBrush 的 `ZStartup\ZPlugs64`（ZBrush 2026 是 `ZData\ZPlugs64`）。找不到时，把 ZBrush 安装目录拖到 `install.bat` 上再运行。
3. 每个 ZBrush 版本只需做一次：打开 ZBrush → **Z脚本 › 打开（Load）** → 选择 `ZStartup\ZPlugs64\zz_ZBGuide.txt`（ZBrush 2026 是 `ZData\ZPlugs64\zz_ZBGuide.txt`）。之后每次启动 ZBrush 都会自动加载。从旧版升级的不用再做这一步，下次启动 ZBrush 会自动更新。

卸载：双击 `uninstall.bat`，再按需删除 `C:\ZBGuide`。

## 已知限制

- ZBrush 在前台时，Shift+Q 被插件占用（比如在 ZBrush 的文本框里打不出大写 Q），可在「设置快捷键」里换键。
- 快捷键不能带 Ctrl：按住 Ctrl 悬停时 ZBrush 会弹出自己的提示框把按键吃掉。F 功能键也不支持。
- 面板标题（如「子工具」）本身不是可识别的界面元素，按快捷键会提示“这里没有可识别的按钮”。
- 说明由作者根据使用经验整理，难免有不准确的地方，欢迎提 Issue 或 PR 修正。

## 它是怎么工作的

```
你按 Shift+Q
  └─ ZBGuide.exe（常驻，低级键盘钩子）在输入法之前接住按键，
     改发插件按钮真正绑定的内部组合 Ctrl+Alt+Shift+K
       └─ ZScript 插件按钮被触发 → [Sleep] 等按键抬起 / 鼠标移动事件
          → 事件带回“鼠标下的界面元素 ID” → [IGetTitle,id,1] 得到英文路径
          → 写入 C:\ZBGuide\q.txt
            └─ ZBGuide.exe 查知识库，在鼠标旁边画出说明窗口
```

开发中踩到的 ZScript 细节（Sleep 事件、热键编码、按钮重跑、输入法等）记在 [`docs/开发笔记.md`](docs/开发笔记.md)。

## 目录

| 路径 | 内容 |
|---|---|
| `zscript/generate_plugin.py` | 生成 ZScript 插件（纯 ASCII，中文在运行时用 StrFromAsc 拼出） |
| `build/2025`、`build/2022` | 生成好的插件 `zz_ZBGuide.txt` |
| `helper/ZBGuide.cs` | 提示窗程序（C#，`build_helper.bat` 用系统自带 csc 编译） |
| `helper/default_hotkeys.txt` | ZBrush 默认快捷键表，用于冲突检查 |
| `kb/` | 中文知识库 |
| `docs/manual.html` | 使用说明 |
| `data/`、`tools/coverage.py` | ZBrush 2022 界面元素清单和知识库覆盖率统计 |
| `extras/bevelpro_zh/` | 附带小工具：让 ZBrush 2025 的 BevelPro 插件显示中文界面 |

## 参与

欢迎补充和修正说明：按 [`kb/00_格式说明.txt`](kb/00_格式说明.txt) 的格式编辑 `kb/*.txt` 提交 PR。

## 许可

[AGPL-3.0](LICENSE)。ZBrush 是 Maxon 的商标，本项目与 Maxon 无关。
