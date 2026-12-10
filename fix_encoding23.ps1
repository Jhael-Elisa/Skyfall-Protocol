$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = [System.Collections.Generic.Dictionary[string,string]]::new()
$replacements.Add('d�nde', 'dónde')
$replacements.Add('c�mo', 'cómo')
$replacements.Add('qu�', 'qué')
$replacements.Add('qui�n', 'quién')
$replacements.Add('cu�ndo', 'cuándo')
$replacements.Add('d�nde', 'dónde')
$replacements.Add('porqu�', 'porqué')
$replacements.Add('por qu�', 'por qué')
$replacements.Add('cu�nto', 'cuánto')
$replacements.Add('cu�nta', 'cuánta')
$replacements.Add('cu�ntos', 'cuántos')
$replacements.Add('cu�ntas', 'cuántas')
$replacements.Add('ad�n', 'adán')
$replacements.Add('ed�n', 'edén')
$replacements.Add('ir�n', 'irán')
$replacements.Add('har�n', 'harán')
$replacements.Add('estar�n', 'estarán')
$replacements.Add('habr�n', 'habrán')
$replacements.Add('podr�n', 'podrán')
$replacements.Add('querr�n', 'querrán')
$replacements.Add('sabr�n', 'sabrán')
$replacements.Add('pondr�n', 'pondrán')
$replacements.Add('pondr�', 'pondrá')
$replacements.Add('pondr�s', 'pondrás')
$replacements.Add('pondremos', 'pondremos')
$replacements.Add('pondr�is', 'pondréis')
$replacements.Add('pondr�n', 'pondrán')

foreach ($file in $files) {
    $content = Get-Content $file.FullName -Raw -Encoding UTF8
    $original = $content
    foreach ($pair in $replacements.GetEnumerator()) {
        $content = $content.Replace($pair.Key, $pair.Value)
    }
    if ($content -ne $original) {
        Set-Content -Path $file.FullName -Value $content -Encoding UTF8
        $fixed++
        Write-Host 'Fixed: ' $file.FullName
    }
}
Write-Host 'Total files fixed: ' $fixed
