# ZBrush 学习指南 卸载脚本（由 uninstall.bat 调用）
$script:argsIn = $args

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

Get-Process ZBGuide -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
# a force-stopped helper leaves alive.flag behind; the plugin would then never start it again
Remove-Item "C:\ZBGuide\alive.flag" -Force -ErrorAction SilentlyContinue
foreach ($z in (Find-ZBrush)) {
  Set-ZbgHotkey $z $false
  foreach ($f in 'zz_ZBGuide.txt','zz_ZBGuide.zsc','ZBGuide.txt','ZBGuide.zsc') {
    foreach ($d in 'ZStartup\ZPlugs64','ZData\ZPlugs64') {
      $p = Join-Path $z "$d\$f"
      if (Test-Path $p) { Remove-Item $p -Force; Write-Host "已删除 $p" }
    }
  }
}
Write-Host 'C:\ZBGuide 里有你可能修改过的知识库，没有自动删除；不需要的话请手动删除这个文件夹。'
