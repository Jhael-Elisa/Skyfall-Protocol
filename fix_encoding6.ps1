$gameModesPath = "Assets\01_Scripts\GameModes"
$fixedCount = 0

Get-ChildItem -Path $gameModesPath -Recurse -Filter "*.cs" | ForEach-Object {
    $filePath = $_.FullName
    $bytes = [System.IO.File]::ReadAllBytes($filePath)
    $originalBytes = $bytes.Clone()
    
    # Convert to string for easier manipulation
    $content = [System.Text.Encoding]::UTF8.GetString($bytes)
    $original = $content
    
    # Fix the pattern: backslash + $ + backslash + "  ->  $ + "
    $content = $content -replace '[\\]\$[\\]"', '$"'
    
    if ($content -ne $original) {
        $newBytes = [System.Text.Encoding]::UTF8.GetBytes($content)
        [System.IO.File]::WriteAllBytes($filePath, $newBytes)
        $fixedCount++
        Write-Host "Fixed: $filePath"
    }
}

Write-Host "`nTotal files fixed: $fixedCount"
