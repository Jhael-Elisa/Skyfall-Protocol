$gameModesPath = "Assets\01_Scripts\GameModes"
$fixedCount = 0

Get-ChildItem -Path $gameModesPath -Recurse -Filter "*.cs" | ForEach-Object {
    $filePath = $_.FullName
    $content = Get-Content $filePath -Raw -Encoding UTF8
    $original = $content
    
    # Fix the pattern: backslash + $ + backslash + "  ->  $ + "
    # This handles the corrupted string interpolation syntax
    $content = $content -replace '\\\\\$\\\\"', '$"'
    
    if ($content -ne $original) {
        Set-Content -Path $filePath -Value $content -Encoding UTF8
        $fixedCount++
        Write-Host "Fixed: $filePath"
    }
}

Write-Host "`nTotal files fixed: $fixedCount"
