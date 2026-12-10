$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = @{
    'com�n' = 'común'
    'l�gica' = 'lógica'
    'configuraci�n' = 'configuración'
    'inicializaci�n' = 'inicialización'
    'espec�fica' = 'específica'
    'espec�ficos' = 'específicos'
    'espec�fico' = 'específico'
    'eliminaci�n' = 'eliminación'
    'reaparici�n' = 'reaparición'
    'poblaci�n' = 'población'
    'operaci�n' = 'operación'
    'condici�n' = 'condición'
    'posici�n' = 'posición'
    'rotaci�n' = 'rotación'
    'aceleraci�n' = 'aceleración'
    'generaci�n' = 'generación'
    'creaci�n' = 'creación'
    'destrucci�n' = 'destrucción'
    'construcci�n' = 'construcción'
    'instrucci�n' = 'instrucción'
    'producci�n' = 'producción'
    'reproducci�n' = 'reproducción'
    'introducci�n' = 'introducción'
    'decis�n' = 'decisión'
    'visi�n' = 'visión'
    'misi�n' = 'misión'
    'versi�n' = 'versión'
    'regi�n' = 'región'
    'naci�n' = 'nación'
    'estaci�n' = 'estación'
    'acci�n' = 'acción'
    'reacci�n' = 'reacción'
    'interacci�n' = 'interacción'
    'transacci�n' = 'transacción'
    'fracci�n' = 'fracción'
    'proporci�n' = 'proporción'
    'distribuci�n' = 'distribución'
    'contribuci�n' = 'contribución'
    'atribuci�n' = 'atribución'
    'sol�n' = 'solución'
    'resoluci�n' = 'resolución'
    'evoluci�n' = 'evolución'
    'revoluci�n' = 'revolución'
    'involuci�n' = 'involución'
    'absoluci�n' = 'absolución'
    'ejecuci�n' = 'ejecución'
    'persecuti�n' = 'persecución'
    'prosecuti�n' = 'prosecución'
    'inclusi�n' = 'inclusión'
    'exclusi�n' = 'exclusión'
    'diluci�n' = 'dilución'
    'contaminaci�n' = 'contaminación'
}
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
