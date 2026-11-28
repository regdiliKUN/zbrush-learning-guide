# BevelPro 中文界面（可选）

ZBrush 自带的 BevelPro 插件本身有中文翻译（`BevelData/translations.csv` 的 ZH 列），但用自定义语言包（例如第三方汉化）时它不会自动显示中文。

## ZBrush 2025
插件启动 `BevelPro.exe` 时把语言写在命令行最后一个参数（如 `EN`）。做法：

1. 编译：`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:exe /out:BevelPro.exe BevelProZh.cs`
2. 关闭 ZBrush，把 `ZStartup\ZPlugs64\BevelData\BevelPro.exe` 改名为 `BevelPro_original.exe`
3. 把编译出的 `BevelPro.exe` 放进同一目录。它会把语言参数换成 `ZH` 再启动原程序。

恢复：删除转接用的 `BevelPro.exe`，把 `BevelPro_original.exe` 改回原名。

## ZBrush 2022
插件不传语言参数，BevelPro 读取 `C:\Users\Public\Documents\ZBrushData2022\ZPluginData\BevelData\style.txt` 的最后一行。把最后一行改成 `ZH`，并把文件设为只读（插件每次启动会重写它）。
