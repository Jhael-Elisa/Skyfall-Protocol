# PowerShell script to fix C# string literals with embedded newlines

function Fix-CSharpFile {
    param([string]$FilePath)
    
    $content = Get-Content $FilePath -Raw -Encoding UTF8
    $original = $content
    
    # Fix pattern: $"{...} ... newline(...)"
    $content = $content -replace '(\$"[^"]*)\n(\s*\([^"]*")', '$1\n$2'
    
    # Fix pattern: $"..."newline$"..." - continuation of interpolated string on next line
    $content = $content -replace '(\$"[^"]*)\n(\s*\$"[^"]*")', '$1\n$2'
    
    # Fix pattern: string = newline$"..." - broken assignment
    $content = $content -replace '(=\s*\$"[^"]*)\n(\s*[^"]*")', '$1\n$2'
    
    # Fix: text = newline$"..." patterns more generally
    $content = $content -replace '(\.text\s*=\s*\$"[^"]*)\n(\s*[^"]*")', '$1\n$2'
    
    # Fix: return $"..."newline..." patterns
    $content = $content -replace '(return\s+\$"[^"]*)\n(\s*[^"]*")', '$1\n$2'
    
    # Fix: Post($"..."newline...) patterns
    $content = $content -replace '(Post\(\$"[^"]*)\n(\s*[^"]*")', '$1\n$2'
    
    # Fix: Debug.Log($"..."newline...) patterns
    $content = $content -replace '(Debug\.Log\(\$"[^"]*)\n(\s*[^"]*")', '$1\n$2'
    
    # Fix any remaining $" with literal newline before closing quote
    # More aggressive: find $"..." that spans multiple lines without closing
    $lines = $content -split "`n"
    $fixedLines = @()
    $i = 0
    while ($i -lt $lines.Count) {
        $line = $lines[$i]
        # Check if line has an interpolated string that doesn't close
        if ($line -match '\$"' -and ($line.Split('"').Count % 2 -eq 0)) {
            # This line has an unclosed interpolated string
            # Look ahead to find the closing quote
            $combined = $line
            $j = $i + 1
            while ($j -lt $lines.Count -and ($combined.Split('"').Count % 2 -eq 0)) {
                $combined += "`n" + $lines[$j]
                $j++
            }
            # Now combined has the full string - replace newlines with \n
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
        Set-Content -Path $FilePath -Value $content -Encoding UTF8
        return $true
    }
    return $false
}

# Process all GameMode files
$gameModesPath = "Assets\01_Scripts\GameModes"
$fixedCount = 0
Get-ChildItem -Path $gameModesPath -Recurse -Filter "*.cs" | ForEach-Object {
    if (Fix-CSharpFile $_.FullName) {
        $fixedCount++
        Write-Host "Fixed: $($_.FullName)"
    }
}

Write-Host "`nTotal files fixed: $fixedCount"
