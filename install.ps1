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

if (Get-Process ZBrush -ErrorAction SilentlyContinue) {
  Write-Host '请先关闭 ZBrush 再安装（ZBrush 运行时替换插件文件会让插件失效）。' -ForegroundColor Yellow
  exit 1
}
Get-Process ZBGuide -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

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
Copy-Item "$root\kb\*.txt" "$dst\kb" -Force   # 覆盖自带文件，保留你自己新建的知识库文件
Write-Host "已安装到 $dst"

# 3. 放进每个找到的 ZBrush
$done = 0
foreach ($z in (Find-ZBrush)) {
  $plug = Join-Path $z 'ZStartup\ZPlugs64'
  if (-not (Test-Path $plug)) { $plug = Join-Path $z 'ZData\ZPlugs64' }   # ZBrush 2026 起插件目录改到 ZData
  if (-not (Test-Path $plug)) { continue }
  $ver = '2025'
  if ($z -match '20(1\d|2[0-4])') { $ver = '2022' }
  Copy-Item "$root\build\$ver\ZBGuide.txt" $plug -Force
  if (Test-Path "$plug\ZBGuide.zsc") { Remove-Item "$plug\ZBGuide.zsc" -Force }
  Write-Host "已放入：$plug\ZBGuide.txt"
  $done++
}
if ($done -eq 0) {
  Write-Host '没有自动找到 ZBrush。请把 ZBrush 安装目录拖到 install.bat 上再运行一次，' -ForegroundColor Yellow
  Write-Host '或者手动把 build\2025\ZBGuide.txt 复制到 ZBrush 安装目录\ZStartup\ZPlugs64\（2026 是 ZData\ZPlugs64\）' -ForegroundColor Yellow
}
Write-Host ''
Write-Host '最后一步（每个 ZBrush 版本只需一次）：' -ForegroundColor Cyan
Write-Host '  打开 ZBrush → Z脚本(ZScript) → 打开(Load) → 选择 ZStartup\ZPlugs64\ZBGuide.txt（2026 是 ZData\ZPlugs64\ZBGuide.txt）'
Write-Host '  之后 Z插件 菜单里就有「学习指南」，以后启动 ZBrush 会自动加载。'
Write-Host '  用法：鼠标停在任意按钮上，按 Shift+Q。'
