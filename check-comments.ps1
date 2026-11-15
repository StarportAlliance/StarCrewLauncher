$root = $PSScriptRoot
$files = Get-ChildItem -LiteralPath $root -Recurse -File -Include *.cs, *.xaml, *.resw, *.csproj, *.props, *.targets, .editorconfig |
    Where-Object { $_.FullName -notmatch '\\(bin|obj|\.git|\.vs)\\' }

$hits = foreach ($file in $files) {
    $pattern = if ($file.Name -eq '.editorconfig') { '^\s*#' } else { '^\s*(//|<!--)' }
    $lines = [System.IO.File]::ReadAllLines($file.FullName)
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match $pattern) {
            '{0}:{1}: {2}' -f $file.FullName.Substring($root.Length + 1), ($i + 1), $lines[$i].Trim()
        }
    }
}

if ($hits) {
    Write-Host 'FAIL: code and resource files must not contain comments (see Launcher/AGENTS.md; record pitfalls in PITFALLS.md):'
    $hits | ForEach-Object { Write-Host "  $_" }
    exit 1
}

Write-Host "OK: no comments in $($files.Count) scanned files."
