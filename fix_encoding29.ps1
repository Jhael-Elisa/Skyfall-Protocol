$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = [System.Collections.Generic.Dictionary[string,string]]::new()
$replacements.Add('f�sico', 'físico')
$replacements.Add('f�sica', 'física')
$replacements.Add('f�sicos', 'físicos')
$replacements.Add('f�sicas', 'físicas')
$replacements.Add('ca�da', 'caída')
$replacements.Add('ca�das', 'caídas')
$replacements.Add('parab�lica', 'parabólica')
$replacements.Add('parab�lico', 'parabólico')
$replacements.Add('parab�licas', 'parabólicas')
$replacements.Add('parab�licos', 'parabólicos')
$replacements.Add('detecci�n', 'detección')
$replacements.Add('detecciones', 'detecciones')
$replacements.Add('precis�n', 'precisión')
$replacements.Add('precisiones', 'precisiones')
$replacements.Add('expl�cito', 'explícito')
$replacements.Add('expl�cita', 'explícita')
$replacements.Add('expl�citos', 'explícitos')
$replacements.Add('expl�citas', 'explícitas')
$replacements.Add('jabal�es', 'jabalíes')
$replacements.Add('jabal�', 'jabalí')
$replacements.Add('animaci�n', 'animación')
$replacements.Add('animaciones', 'animaciones')
$replacements.Add('simulaci�n', 'simulación')
$replacements.Add('simulaciones', 'simulaciones')
$replacements.Add('colisi�n', 'colisión')
$replacements.Add('colisiones', 'colisiones')
$replacements.Add('visi�n', 'visión')
$replacements.Add('visiones', 'visiones')
$replacements.Add('misi�n', 'misión')
$replacements.Add('misiones', 'misiones')
$replacements.Add('versi�n', 'versión')
$replacements.Add('versiones', 'versiones')
$replacements.Add('opci�n', 'opción')
$replacements.Add('opciones', 'opciones')
$replacements.Add('configuraci�n', 'configuración')
$replacements.Add('configuraciones', 'configuraciones')
$replacements.Add('informaci�n', 'información')
$replacements.Add('informaciones', 'informaciones')
$replacements.Add('instrucci�n', 'instrucción')
$replacements.Add('instrucciones', 'instrucciones')
$replacements.Add('construcci�n', 'construcción')
$replacements.Add('construcciones', 'construcciones')
$replacements.Add('destrucci�n', 'destrucción')
$replacements.Add('destrucciones', 'destrucciones')
$replacements.Add('producci�n', 'producción')
$replacements.Add('producciones', 'producciones')
$replacements.Add('introducci�n', 'introducción')
$replacements.Add('introducciones', 'introducciones')
$replacements.Add('conclusi�n', 'conclusión')
$replacements.Add('conclusiones', 'conclusiones')
$replacements.Add('decisi�n', 'decisión')
$replacements.Add('decisiones', 'decisiones')
$replacements.Add('visi�n', 'visión')
$replacements.Add('visiones', 'visiones')
$replacements.Add('misi�n', 'misión')
$replacements.Add('misiones', 'misiones')
$replacements.Add('versi�n', 'versión')
$replacements.Add('versiones', 'versiones')
$replacements.Add('opci�n', 'opción')
$replacements.Add('opciones', 'opciones')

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
