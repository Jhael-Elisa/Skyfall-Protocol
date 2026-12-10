$content = Get-Content "Assets\01_Scripts\Paintball\PaintballShooter.cs" -Raw -Encoding UTF8

# Fix the standalone single quotes lines
$content = $content.Replace("          '" + "`r`n", "")
$content = $content.Replace("          '" + "`n", "")

# Fix the ActivePowerUpLabel property
$content = $content.Replace("'""", '" + ""', "Speed + RapidFire")
$content = $content.Replace("'""", '" + ""', "Speed")
$content = $content.Replace("'""", '" + ""', "RapidFire")
$content = $content.Replace("'""", '" + ""', "Shield")

# Also fix any remaining single quote lines
$content = $content -replace "^\s+'\s*\r?\n", ""

Set-Content "Assets\01_Scripts\Paintball\PaintballShooter.cs" -Value $content -Encoding UTF8
Write-Host "Fixed PaintballShooter.cs"
