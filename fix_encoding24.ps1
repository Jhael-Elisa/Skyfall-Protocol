$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = [System.Collections.Generic.Dictionary[string,string]]::new()
$replacements.Add('cambi�', 'cambió')
$replacements.Add('cambia', 'cambia')
$replacements.Add('s� ', 'sí ')
$replacements.Add('s�,', 'sí,')
$replacements.Add('s�.', 'sí.')
$replacements.Add('s�;', 'sí;')
$replacements.Add('s�:', 'sí:')
$replacements.Add('s�)', 'sí)')
$replacements.Add('s�}', 'sí}')
$replacements.Add('s�]', 'sí]')
$replacements.Add('s�>', 'sí>')
$replacements.Add('s�?', 'sí?')
$replacements.Add('s�!', 'sí!')
$replacements.Add('no s�', 'no sí')
$replacements.Add('si s�', 'si sí')
$replacements.Add('y s�', 'y sí')
$replacements.Add('o s�', 'o sí')
$replacements.Add('pero s�', 'pero sí')
$replacements.Add('s� que', 'sí que')
$replacements.Add('s� tiene', 'sí tiene')
$replacements.Add('s� es', 'sí es')
$replacements.Add('s� fue', 'sí fue')
$replacements.Add('s� sera', 'sí será')
$replacements.Add('s� ser�', 'sí será')
$replacements.Add('s� puedo', 'sí puedo')
$replacements.Add('s� puedes', 'sí puedes')
$replacements.Add('s� puede', 'sí puede')
$replacements.Add('s� podemos', 'sí podemos')
$replacements.Add('s� podéis', 'sí podéis')
$replacements.Add('s� pueden', 'sí pueden')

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
