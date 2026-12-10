$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = [System.Collections.Generic.Dictionary[string,string]]::new()
$replacements.Add('Estad�sticas', 'Estadísticas')
$replacements.Add('anfitri�n', 'anfitrión')
$replacements.Add('v�ctima', 'víctima')
$replacements.Add('recibi�', 'recibió')
$replacements.Add('inici�', 'inició')
$replacements.Add('anfitri�n', 'anfitrión')
$replacements.Add('m�quina', 'máquina')
$replacements.Add('env�a', 'envía')
$replacements.Add('c�psula', 'cápsula')
$replacements.Add('Predicci�n', 'Predicción')
$replacements.Add('tambi�n', 'también')
$replacements.Add('lanz�', 'lanzó')
$replacements.Add('cuenta atr�s', 'cuenta atrás')
$replacements.Add('atr�s', 'atrás')
$replacements.Add('�{attackerName}', '¡{attackerName}')
$replacements.Add('marc�', 'marcó')
$replacements.Add('�ltimo', 'último')
$replacements.Add('�ltima', 'última')
$replacements.Add('�ltimos', 'últimos')
$replacements.Add('�ltimas', 'últimas')
$replacements.Add('r�pido', 'rápido')
$replacements.Add('r�pida', 'rápida')
$replacements.Add('r�pidos', 'rápidos')
$replacements.Add('r�pidas', 'rápidas')
$replacements.Add('f�cil', 'fácil')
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
$replacements.Add('m�ximo', 'máximo')
$replacements.Add('m�xima', 'máxima')
$replacements.Add('m�ximos', 'máximos')
$replacements.Add('m�ximas', 'máximas')
$replacements.Add('m�nimo', 'mínimo')
$replacements.Add('m�nima', 'mínima')
$replacements.Add('m�nimos', 'mínimos')
$replacements.Add('m�nimas', 'mínimas')
$replacements.Add('p�blico', 'público')
$replacements.Add('p�blica', 'pública')
$replacements.Add('p�blicos', 'públicos')
$replacements.Add('p�blicas', 'públicas')
$replacements.Add('privado', 'privado')
$replacements.Add('privada', 'privada')
$replacements.Add('privados', 'privados')
$replacements.Add('privadas', 'privadas')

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
