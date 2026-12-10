# Fix encoding issues in C# files

$gameModesPath = "Assets\01_Scripts\GameModes"
$fixedCount = 0

Get-ChildItem -Path $gameModesPath -Recurse -Filter "*.cs" | ForEach-Object {
    $filePath = $_.FullName
    $content = Get-Content $filePath -Raw -Encoding UTF8
    $original = $content
    
    # Fix escaped dollar signs in string interpolation: \$" -> $"
    $content = $content -replace '\\\\\$"', '$"'
    
    # Fix escaped newlines in strings: \\n -> \n (but only inside string literals)
    # This is more complex, let's do a simpler fix first
    
    # Fix any remaining literal backslash-n in interpolated strings
    $content = $content -replace '(\$"[^"]*)\\\\n([^"]*")', '$1\n$2'
    
    # Fix broken strings that span multiple lines - more aggressive fix
    $lines = $content -split "`n"
    $fixedLines = @()
    $i = 0
    while ($i -lt $lines.Count) {
        $line = $lines[$i]
        # Check if line has an interpolated string that doesn't close (odd number of quotes)
        $quoteCount = ($line -split '"').Count - 1
        if ($line -match '\$"' -and ($quoteCount % 2 -eq 1)) {
            # This line has an unclosed interpolated string
            # Look ahead to find the closing quote
            $combined = $line
            $j = $i + 1
            while ($j -lt $lines.Count -and (($combined -split '"').Count - 1) % 2 -eq 1) {
                $combined += "`n" + $lines[$j]
                $j++
            }
            # Now combined has the full string - replace literal newlines with \n
            $combined = $combined -replace "`n", '\n'
            $fixedLines += $combined
            $i = $j
        } else {
            $fixedLines += $line
            $i++
        }
    }
    
    $content = $fixedLines -join "`n"
    
    if ($content -ne $original) {
        Set-Content -Path $filePath -Value $content -Encoding UTF8
        $fixedCount++
        Write-Host "Fixed: $filePath"
    }
}

Write-Host "`nTotal files fixed: $fixedCount"
