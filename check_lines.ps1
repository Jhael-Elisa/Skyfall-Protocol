$content = Get-Content "Assets\01_Scripts\Paintball\PaintballShooter.cs" -Raw -Encoding UTF8
$lines = $content -split "`n"
for($i=0; $i -lt $lines.Count; $i++) {
    $l = $lines[$i].Trim()
    if ($l -eq "'" -or $l -eq "    '" -or $l -eq "        '") {
        Write-Host "Line $i: [$l]"
    }
}
