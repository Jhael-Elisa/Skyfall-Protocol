$gameModesPath = "Assets\01_Scripts\GameModes"
$fixedCount = 0

Get-ChildItem -Path $gameModesPath -Recurse -Filter "*.cs" | ForEach-Object {
    $filePath = $_.FullName
    $content = Get-Content $filePath -Raw -Encoding UTF8
    $original = $content
    
    # Fix escaped dollar signs in string interpolation: \$" -> $"
    $content = $content -replace '\$"', '$"'
    
    # Fix double-escaped newlines: \\n -> \n
    $content = $content -replace '\\\\n', '\n'
    
    # Fix any literal \n in interpolated strings (should be actual newlines or \n)
    # This handles cases where \n appears inside $"" strings
    
    if ($content -ne $original) {
        Set-Content -Path $filePath -Value $content -Encoding UTF8
        $fixedCount++
        Write-Host "Fixed: $filePath"
    }
}

Write-Host "`nTotal files fixed: $fixedCount"
