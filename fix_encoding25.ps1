$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = [System.Collections.Generic.Dictionary[string,string]]::new()
$replacements.Add('�ltimo', 'último')
$replacements.Add('�ltima', 'última')
$replacements.Add('�ltimos', 'últimos')
$replacements.Add('�ltimas', 'últimas')
$replacements.Add('s�bita', 'súbita')
$replacements.Add('s�bito', 'súbito')
$replacements.Add('s�bitas', 'súbitas')
$replacements.Add('s�bitos', 'súbitos')
$replacements.Add('�nico', 'único')
$replacements.Add('�nica', 'única')
$replacements.Add('�nicos', 'únicos')
$replacements.Add('�nicas', 'únicas')
$replacements.Add('�til', 'útil')
$replacements.Add('�tiles', 'útiles')
$replacements.Add('�ltimo', 'último')
$replacements.Add('�ltima', 'última')
$replacements.Add('�ltimos', 'últimos')
$replacements.Add('�ltimas', 'últimas')
$replacements.Add('r�pido', 'rápido')
$replacements.Add('r�pida', 'rápida')
$replacements.Add('r�pidos', 'rápidos')
$replacements.Add('r�pidas', 'rápidas')
$replacements.Add('f�cil', 'fácil')
$replacements.Add('f�cil', 'fácil')
$replacements.Add('f�ciles', 'fáciles')
$replacements.Add('f�ciles', 'fáciles')
$replacements.Add('dif�cil', 'difícil')
$replacements.Add('dif�ciles', 'difíciles')
$replacements.Add('v�lido', 'válido')
$replacements.Add('v�lida', 'válida')
$replacements.Add('v�lidos', 'válidos')
$replacements.Add('v�lidas', 'válidas')
$replacements.Add('inv�lido', 'inválido')
$replacements.Add('inv�lida', 'inválida')
$replacements.Add('inv�lidos', 'inválidos')
$replacements.Add('inv�lidas', 'inválidas')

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
