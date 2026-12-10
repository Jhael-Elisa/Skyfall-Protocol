$content = Get-Content "Assets\01_Scripts\Paintball\PaintballShooter.cs" -Raw -Encoding UTF8
$q = [char]34
$quote = [char]39
$pattern = "return   " + $quote + $q + $q + $quote + ", " + $quote + $q + $quote + " ;"
$content = $content.Replace($pattern, "return `"Speed + RapidFire`";")
$content = $content.Replace($pattern, "return `"Speed`";")
$content = $content.Replace($pattern, "return `"RapidFire`";")
$content = $content.Replace($pattern, "return `"Shield`";")
# Also remove standalone single quote lines
$content = $content -replace "^\s+'\s*\r?\n", ""
Set-Content "Assets\01_Scripts\Paintball\PaintballShooter.cs" -Value $content -Encoding UTF8
Write-Host "Fixed"
