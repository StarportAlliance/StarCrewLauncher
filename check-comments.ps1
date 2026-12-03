$root = $PSScriptRoot
$tracked = @(git -C $root ls-files -co --exclude-standard)
if ($LASTEXITCODE -ne 0) {
    Write-Host 'FAIL：git ls-files 执行失败，无法枚举待检查文件。'
    exit 1
}

$files = $tracked |
    Where-Object {
        $_ -match '\.(cs|xaml|resw|csproj|props|targets)$' -or
        [System.IO.Path]::GetFileName($_) -eq '.editorconfig'
    } |
    ForEach-Object { Join-Path $root $_ }

$hits = foreach ($file in $files) {
    $name = [System.IO.Path]::GetFileName($file)
    $extension = [System.IO.Path]::GetExtension($file)
    $pattern = if ($name -eq '.editorconfig') { '^\s*#' } else { '^\s*(//|<!--)' }
    $lines = [System.IO.File]::ReadAllLines($file)
    $inResxHeader = $false
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($inResxHeader) {
            if ($lines[$i] -match '^\s*-->\s*$') { $inResxHeader = $false }
            continue
        }
        if ($extension -eq '.resw' -and $lines[$i] -match '^\s*<!--\s*$' -and
            $i + 1 -lt $lines.Count -and $lines[$i + 1] -match '^\s*Microsoft ResX Schema\s*$') {
            $inResxHeader = $true
            continue
        }
        if ($lines[$i] -match $pattern) {
            '{0}:{1}: {2}' -f $file.Substring($root.Length + 1), ($i + 1), $lines[$i].Trim()
        }
    }
}

if ($hits) {
    Write-Host 'FAIL：代码与资源文件禁止包含注释：'
    $hits | ForEach-Object { Write-Host "  $_" }
    exit 1
}

Write-Host "注释检查通过。"
