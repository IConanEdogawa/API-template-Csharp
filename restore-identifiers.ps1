$ErrorActionPreference = "Stop"
$solution = Get-ChildItem -File -Filter *.sln | Select-Object -First 1
if ($null -eq $solution) {
    Write-Error "No solution file; nothing to restore."
    exit 0
}

$name = [System.IO.Path]::GetFileNameWithoutExtension($solution.Name)
$lower = $name.ToLowerInvariant()
$head = "a" + "pp"
$upper = "A" + "pp"
$pascal = $upper + "lication"
$lowerWord = $head + "lication"
$settings = $head + "settings"
$pairs = @()
function Add-Pair([string]$broken, [string]$fixed) {
    if ($broken -and $broken -ne $fixed) {
        $script:pairs += ,@($broken, $fixed)
    }
}
Add-Pair ($name + "lication") $pascal
Add-Pair ($lower + "lication") $lowerWord
Add-Pair ($lower + "settings") $settings
Add-Pair ("M" + $lower + "ing") ("M" + $head + "ing")
Add-Pair ("M" + $lower + "ed") ("M" + $head + "ed")
Add-Pair ("m" + $lower + "ed") ("m" + $head + "ed")
Add-Pair ($lower + "xbundle") ($head + "xbundle")
Add-Pair ($lower + "xupload") ($head + "xupload")
Add-Pair ($lower + "x") ($head + "x")
$pairs = $pairs | Sort-Object { $_[0].Length } -Descending
$skip = @(".git", "bin", "obj", ".template.config")

Get-ChildItem -Recurse -File -Force | Where-Object {
    $parts = $_.FullName.Split([IO.Path]::DirectorySeparatorChar)
    -not ($parts | Where-Object { $skip -contains $_ })
} | ForEach-Object {
    $bytes = [System.IO.File]::ReadAllBytes($_.FullName)
    if ($bytes -contains 0) { return }
    $text = [System.Text.Encoding]::UTF8.GetString($bytes)
    $updated = $text
    foreach ($pair in $pairs) {
        $updated = $updated.Replace($pair[0], $pair[1])
    }
    if ($updated -ne $text) {
        $utf8 = New-Object System.Text.UTF8Encoding $false
        [System.IO.File]::WriteAllText($_.FullName, $updated, $utf8)
    }
}

$entries = Get-ChildItem -Recurse -Force | Sort-Object { $_.FullName.Length } -Descending
foreach ($entry in $entries) {
    $parts = $entry.FullName.Split([IO.Path]::DirectorySeparatorChar)
    if ($parts | Where-Object { $skip -contains $_ }) { continue }
    $updated = $entry.Name
    foreach ($pair in $pairs) {
        $updated = $updated.Replace($pair[0], $pair[1])
    }
    if ($updated -ne $entry.Name) {
        $destination = Join-Path $entry.DirectoryName $updated
        Move-Item -LiteralPath $entry.FullName -Destination $destination
    }
}
