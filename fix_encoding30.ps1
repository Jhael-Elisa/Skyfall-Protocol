$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = [System.Collections.Generic.Dictionary[string,string]]::new()
$replacements.Add('aut�nomo', 'autónomo')
$replacements.Add('aut�noma', 'autónoma')
$replacements.Add('aut�nomos', 'autónomos')
$replacements.Add('aut�nomas', 'autónomas')
$replacements.Add('Duraci�n', 'Duración')
$replacements.Add('duraci�n', 'duración')
$replacements.Add('duraciones', 'duraciones')
$replacements.Add('par�n', 'parón')
$replacements.Add('parones', 'parones')
$replacements.Add('par�metro', 'parámetro')
$replacements.Add('par�metros', 'parámetros')
$replacements.Add('180�', '180°')
$replacements.Add('90�', '90°')
$replacements.Add('45�', '45°')
$replacements.Add('360�', '360°')
$replacements.Add('270�', '270°')
$replacements.Add('�ngulo', 'ángulo')
$replacements.Add('�ngulos', 'ángulos')
$replacements.Add('�ngula', 'ángula')
$replacements.Add('�ngulas', 'ángulas')
$replacements.Add('tri�ngulo', 'triángulo')
$replacements.Add('tri�ngulos', 'triángulos')
$replacements.Add('rect�ngulo', 'rectángulo')
$replacements.Add('rect�ngulos', 'rectángulos')
$replacements.Add('pol�gono', 'polígono')
$replacements.Add('pol�gonos', 'polígonos')
$replacements.Add('hex�gono', 'hexágono')
$replacements.Add('hex�gonos', 'hexágonos')
$replacements.Add('pent�gono', 'pentágono')
$replacements.Add('pent�gonos', 'pentágonos')
$replacements.Add('oct�gono', 'octágono')
$replacements.Add('oct�gonos', 'octágonos')
$replacements.Add('dec�gono', 'decágono')
$replacements.Add('dec�gonos', 'decágonos')
$replacements.Add('c�rculo', 'círculo')
$replacements.Add('c�rculos', 'círculos')
$replacements.Add('elipse', 'elipse')
$replacements.Add('elipses', 'elipses')
$replacements.Add('oval', 'oval')
$replacements.Add('ovales', 'ovales')
$replacements.Add('esfera', 'esfera')
$replacements.Add('esferas', 'esferas')
$replacements.Add('cilindro', 'cilindro')
$replacements.Add('cilindros', 'cilindros')
$replacements.Add('cono', 'cono')
$replacements.Add('conos', 'conos')
$replacements.Add('pir�mide', 'pirámide')
$replacements.Add('pir�mides', 'pirámides')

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
