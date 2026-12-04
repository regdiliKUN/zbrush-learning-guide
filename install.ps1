# ZBrush 学习指南 安装脚本（由 install.bat 调用）
$ErrorActionPreference = 'Stop'
$script:argsIn = $args
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dst  = 'C:\ZBGuide'
Write-Host '== ZBrush 学习指南 安装 ==' -ForegroundColor Cyan

function Find-ZBrush {
  # 找出所有装了 ZBrush 的目录：命令行参数 + 各盘符下两层以内含 ZBrush.exe 的文件夹
  $list = New-Object System.Collections.Generic.List[string]
  foreach ($a in $script:argsIn) { if ($a -and (Test-Path (Join-Path $a 'ZBrush.exe'))) { $list.Add($a) } }
  $roots = @()
  foreach ($d in Get-PSDrive -PSProvider FileSystem) {
    if (-not $d.Root -or -not (Test-Path $d.Root)) { continue }
    $roots += $d.Root
    foreach ($pf in 'Program Files','Program Files (x86)') { $p = Join-Path $d.Root $pf; if (Test-Path $p) { $roots += $p } }
  }
  foreach ($r in $roots) {
    Get-ChildItem $r -Directory -ErrorAction SilentlyContinue | ForEach-Object {
      if (Test-Path (Join-Path $_.FullName 'ZBrush.exe')) { $list.Add($_.FullName) }
      Get-ChildItem $_.FullName -Directory -ErrorAction SilentlyContinue | ForEach-Object {
        if (Test-Path (Join-Path $_.FullName 'ZBrush.exe')) { $list.Add($_.FullName) }
      }
    }
  }
  return $list | Select-Object -Unique
}


# ZBrush 2022 drops a hotkey that a plugin sets with ISetHotkey whenever you enter Edit mode or switch
# tools (it reloads its hotkey table). A line in ZBrush's own startup hotkey file keeps it bound.
# Only existing files are changed: the install folder's one and, if present, the user-level one
# (ZBrush reads the user-level file instead when it exists).
$zbgLine = '[ZPLUGIN:学习指南:查看说明,1899] // ZBGuide (Ctrl+Alt+Shift+K, sent by C:/ZBGuide/ZBGuide.exe)'
function Get-HotkeyFiles([string]$z) {
  $files = @()
  foreach ($d in 'ZStartup\HotKeys','ZData\HotKeys') {
    $p = Join-Path $z "$d\StartupHotkeys.txt"
    if (Test-Path $p) { $files += $p }
  }
  $name = Split-Path $z -Leaf
  if ($name -match '20(\d\d)') {
    $p = "$env:PUBLIC\Documents\ZBrushData20$($Matches[1])\ZStartup\Hotkeys\StartupHotkeys.txt"
    if (Test-Path $p) { $files += $p }
  }
  # ZBrush 2026+: per-user folder %APPDATA%\Maxon\<install folder name>_<hash>
  Get-ChildItem "$env:APPDATA\Maxon" -Directory -Filter "$($name)_*" -ErrorAction SilentlyContinue | ForEach-Object {
    $p = Join-Path $_.FullName 'ZStartup\HotKeys\StartupHotkeys.txt'
    if (Test-Path $p) { $files += $p }
  }
  return $files | Select-Object -Unique
}
function Set-ZbgHotkey([string]$z, [bool]$add) {
  $utf8 = New-Object System.Text.UTF8Encoding $false
  foreach ($f in (Get-HotkeyFiles $z)) {
    $lines = [System.Collections.Generic.List[string]]([IO.File]::ReadAllLines($f, $utf8))
    $had = @($lines | Where-Object { $_ -like '*:学习指南:查看说明,*' }).Count -gt 0
    if ($add -and -not $had) {
      if (-not (Test-Path "$f.bak_zbguide")) { Copy-Item $f "$f.bak_zbguide" }
      $lines.Insert([Math]::Min(1, $lines.Count), $zbgLine)
    } elseif (-not $add -and $had) {
      $lines = [System.Collections.Generic.List[string]]($lines | Where-Object { $_ -notlike '*:学习指南:查看说明,*' })
    } else { continue }
    [IO.File]::WriteAllText($f, (($lines -join "`r`n") + "`r`n"), $utf8)
    if ($add) { Write-Host "  已在 ZBrush 热键文件加入学习指南快捷键：$f" } else { Write-Host "  已从 ZBrush 热键文件移除学习指南快捷键：$f" }
  }
}

if (Get-Process ZBrush -ErrorAction SilentlyContinue) {
  Write-Host '请先关闭 ZBrush 再安装（ZBrush 运行时替换插件文件会让插件失效）。' -ForegroundColor Yellow
  exit 1
}
Get-Process ZBGuide -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
# a force-stopped helper leaves alive.flag behind; the plugin would then never start it again
Remove-Item "$dst\alive.flag" -Force -ErrorAction SilentlyContinue

# 1. 提示窗程序：发布包里自带；从源码安装时用 Windows 自带的编译器编译
$exe = Join-Path $root 'helper\ZBGuide.exe'
if (-not (Test-Path $exe)) {
  Write-Host '正在编译 ZBGuide.exe ...'
  & (Join-Path $root 'helper\build_helper.bat') | Out-Null
  if (-not (Test-Path $exe)) { Write-Host '编译失败：需要 .NET Framework 4（Windows 10/11 自带）。' -ForegroundColor Red; exit 1 }
}

# 2. 运行目录
New-Item -ItemType Directory -Force $dst, "$dst\kb" | Out-Null
Copy-Item $exe $dst -Force
Copy-Item "$root\helper\default_hotkeys.txt" $dst -Force
Copy-Item "$root\docs\manual.html" $dst -Force
# kick_<version>.txt/.zsc: written by the plugin itself (ZBrush 2025+ "works only once" fix); start clean
Remove-Item "$dst\kick*" -Force -ErrorAction SilentlyContinue
Copy-Item "$root\kb\*.txt" "$dst\kb" -Force   # 覆盖自带文件，保留你自己新建的知识库文件
Write-Host "已安装到 $dst"

# 3. 放进每个找到的 ZBrush
$done = 0
foreach ($z in (Find-ZBrush)) {
  $plug = Join-Path $z 'ZStartup\ZPlugs64'
  if (-not (Test-Path $plug)) { $plug = Join-Path $z 'ZData\ZPlugs64' }   # ZBrush 2026 起插件目录改到 ZData
  if (-not (Test-Path $plug)) { continue }
  $ver = '2025'
  if ((Split-Path $z -Leaf) -match '20(1\d|2[0-4])') { $ver = '2022' }   # folder name only: a parent like D:\2024软件 must not count
  # the plugin file is zz_ZBGuide so it loads after every other plugin (ZCY reloads a whole hotkey table
  # at startup and would drop this plugin's hotkey); older versions were installed as ZBGuide.*
  $old = Join-Path $plug 'ZBGuide.txt'
  if (Test-Path $old) { Remove-Item $old -Force }
  $oldZsc = Join-Path $plug 'ZBGuide.zsc'
  $zsc = Join-Path $plug 'zz_ZBGuide.zsc'
  if ((Test-Path $oldZsc) -and -not (Test-Path $zsc)) { Move-Item $oldZsc $zsc } elseif (Test-Path $oldZsc) { Remove-Item $oldZsc -Force }
  Copy-Item "$root\build\$ver\zz_ZBGuide.txt" $plug -Force
  # an existing .zsc stays, older than the new .txt: ZBrush recompiles it at the next start (no manual Load)
  (Get-Item (Join-Path $plug 'zz_ZBGuide.txt')).LastWriteTime = Get-Date   # Copy-Item keeps the source's time
  if (Test-Path $zsc) { (Get-Item $zsc).LastWriteTime = (Get-Date).AddMinutes(-1) }
  Write-Host "已放入：$plug\zz_ZBGuide.txt"
  Set-ZbgHotkey $z $true
  $done++
}
if ($done -eq 0) {
  Write-Host '没有自动找到 ZBrush。请把 ZBrush 安装目录拖到 install.bat 上再运行一次，' -ForegroundColor Yellow
  Write-Host '或者手动把 build\2025\zz_ZBGuide.txt 复制到 ZBrush 安装目录\ZStartup\ZPlugs64\（2026 是 ZData\ZPlugs64\）' -ForegroundColor Yellow
}
Write-Host ''
Write-Host '最后一步（第一次安装时每个 ZBrush 版本做一次；从旧版升级的，下次启动 ZBrush 会自动更新）：' -ForegroundColor Cyan
Write-Host '  打开 ZBrush → Z脚本(ZScript) → 打开(Load) → 选择 ZStartup\ZPlugs64\zz_ZBGuide.txt（2026 是 ZData\ZPlugs64\zz_ZBGuide.txt）'
Write-Host '  之后 Z插件 菜单里就有「学习指南」，以后启动 ZBrush 会自动加载。'
Write-Host '  用法：鼠标停在任意按钮上，按 Shift+Q。'
