$content = Get-Content "Assets\01_Scripts\Animals\BoarWander.cs" -Raw -Encoding UTF8
$content = $content -replace '\\"', '"'
Set-Content -Path "Assets\01_Scripts\Animals\BoarWander.cs" -Value $content -Encoding UTF8
Write-Host "Fixed BoarWander.cs"
