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

Get-Process ZBGuide -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
foreach ($z in (Find-ZBrush)) {
  foreach ($f in 'ZBGuide.txt','ZBGuide.zsc') {
    foreach ($d in 'ZStartup\ZPlugs64','ZData\ZPlugs64') {
      $p = Join-Path $z "$d\$f"
      if (Test-Path $p) { Remove-Item $p -Force; Write-Host "已删除 $p" }
    }
  }
}
Write-Host 'C:\ZBGuide 里有你可能修改过的知识库，没有自动删除；不需要的话请手动删除这个文件夹。'
