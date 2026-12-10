$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = [System.Collections.Generic.Dictionary[string,string]]::new()
$replacements.Add('detr�s', 'detrás')
$replacements.Add('atr�s', 'atrás')
$replacements.Add('tras', 'tras')
$replacements.Add('delante', 'delante')
$replacements.Add('encima', 'encima')
$replacements.Add('debajo', 'debajo')
$replacements.Add('dentro', 'dentro')
$replacements.Add('fuera', 'fuera')
$replacements.Add('cerca', 'cerca')
$replacements.Add('lejos', 'lejos')
$replacements.Add('aqu�', 'aquí')
$replacements.Add('all�', 'allí')
$replacements.Add('all�', 'allá')
$replacements.Add('ac�', 'acá')
$replacements.Add('ah�', 'ahí')
$replacements.Add('qu�', 'qué')
$replacements.Add('qui�n', 'quién')
$replacements.Add('c�mo', 'cómo')
$replacements.Add('cu�ndo', 'cuándo')
$replacements.Add('d�nde', 'dónde')
$replacements.Add('cu�nto', 'cuánto')
$replacements.Add('cu�nta', 'cuánta')
$replacements.Add('cu�ntos', 'cuántos')
$replacements.Add('cu�ntas', 'cuántas')
$replacements.Add('porqu�', 'porqué')
$replacements.Add('por qu�', 'por qué')
$replacements.Add('por qu�', 'por qué')
$replacements.Add('para qu�', 'para qué')
$replacements.Add('con qu�', 'con qué')
$replacements.Add('sin qu�', 'sin qué')
$replacements.Add('sobre qu�', 'sobre qué')
$replacements.Add('bajo qu�', 'bajo qué')
$replacements.Add('entre qu�', 'entre qué')
$replacements.Add('hacia qu�', 'hacia qué')
$replacements.Add('desde qu�', 'desde qué')
$replacements.Add('hasta qu�', 'hasta qué')
$replacements.Add('mediante qu�', 'mediante qué')
$replacements.Add('seg�n qu�', 'según qué')
$replacements.Add('conforme a qu�', 'conforme a qué')
$replacements.Add('de acuerdo con qu�', 'de acuerdo con qué')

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
