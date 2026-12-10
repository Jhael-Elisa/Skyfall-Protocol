$replacements = @{
    "Ã¡" = "á"
    "Ã©" = "é"
    "Ã­" = "í"
    "Ã³" = "ó"
    "Ãº" = "ú"
    "Ã±" = "ñ"
    "Ã" + "“" = "Ó"
    "Ã‰" = "É"
    "Ã" + "‘" = "Ñ"
    "Ãœ" = "Ü"
    "Ã¼" = "ü"
    "Ã‡" = "Ç"
    "Ã§" = "ç"
    "Ã€" = "À"
    "Ã¢" = "â"
    "Ãª" = "ê"
    "Ã´" = "ô"
    "Ã»" = "û"
    "Ã¤" = "ä"
    "Ã«" = "ë"
    "Ã¯" = "ï"
    "Ã¶" = "ö"
    "Ã¿" = "ÿ"
    "Ã¦" = "æ"
    "Ã¸" = "ø"
    "Ã " = "à"
    "Ã¨" = "è"
    "Ã¬" = "ì"
    "Ã²" = "ò"
    "Ã¹" = "ù"
    "Ãƒ" = "Ã"
    "ÃƒÂ¡" = "á"
    "ÃƒÂ©" = "é"
    "ÃƒÂ­" = "í"
    "ÃƒÂ³" = "ó"
    "ÃƒÂº" = "ú"
    "ÃƒÂ±" = "ñ"
    "ÃƒÂ" + "“" = "Ó"
    "ÃƒÂ‰" = "É"
    "ÃƒÂ" + "‘" = "Ñ"
    "ÃƒÂœ" = "Ü"
    "ÃƒÂ¼" = "ü"
}

$files = Get-ChildItem "C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts" -Recurse -Filter "*.cs"
$fixed = 0
foreach ($file in $files) {
    $content = Get-Content $file.FullName -Raw
    $original = $content
    foreach ($pair in $replacements.GetEnumerator()) {
        $content = $content.Replace($pair.Key, $pair.Value)
    }
    if ($content -ne $original) {
        Set-Content -Path $file.FullName -Value $content -Encoding UTF8
        $fixed++
        Write-Host "Fixed: $($file.FullName)"
    }
}
Write-Host "Total files fixed: $fixed"
