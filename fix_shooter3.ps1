$content = Get-Content "Assets\01_Scripts\Paintball\PaintballShooter.cs" -Raw -Encoding UTF8

# Fix each return statement individually
$content = $content -replace 'return "Speed \+ RapidFire";', 'return "Speed + RapidFire";'
$content = $content -replace 'if \(_speedBoostTimer > 0f\)\s*return "Speed \+ RapidFire";', 'if (_speedBoostTimer > 0f) return "Speed";'
$content = $content -replace 'if \(_rapidFireTimer > 0f\)\s*return "Speed \+ RapidFire";', 'if (_rapidFireTimer > 0f) return "RapidFire";'
$content = $content -replace 'if \(_stats != null && _stats\.Shield > 0\.5f\)\s*return "Speed \+ RapidFire";', 'if (_stats != null && _stats.Shield > 0.5f) return "Shield";'

# Remove standalone single quote lines
$content = $content -replace "^\s+'\s*\r?\n", ""

Set-Content "Assets\01_Scripts\Paintball\PaintballShooter.cs" -Value $content -Encoding UTF8
Write-Host "Fixed"
