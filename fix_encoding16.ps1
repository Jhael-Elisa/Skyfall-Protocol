$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = @{
    'Autom�tica' = 'Automática'
    'Autom�tico' = 'Automático'
    'Autom�ticas' = 'Automáticas'
    'Autom�ticos' = 'Automáticos'
    'aparici�n' = 'aparición'
    'apariciones' = 'apariciones'
    'Eliminaci�n' = 'Eliminación'
    'Eliminaciones' = 'Eliminaciones'
    'Reaparici�n' = 'Reaparición'
    'Reapariciones' = 'Reapariciones'
    'Posici�n' = 'Posición'
    'Posiciones' = 'Posiciones'
    'Rotaci�n' = 'Rotación'
    'Rotaciones' = 'Rotaciones'
    'Aceleraci�n' = 'Aceleración'
    'Generaci�n' = 'Generación'
    'Creaci�n' = 'Creación'
    'Construcci�n' = 'Construcción'
    'Instrucci�n' = 'Instrucción'
    'Producci�n' = 'Producción'
    'Introducci�n' = 'Introducción'
    'Decisi�n' = 'Decisión'
    'Visi�n' = 'Visión'
    'Misi�n' = 'Misión'
    'Versi�n' = 'Versión'
    'Regi�n' = 'Región'
    'Estaci�n' = 'Estación'
    'Acci�n' = 'Acción'
    'Reacci�n' = 'Reacción'
    'Interacci�n' = 'Interacción'
    'Transacci�n' = 'Transacción'
    'Fracci�n' = 'Fracción'
    'Proporci�n' = 'Proporción'
    'Distribuci�n' = 'Distribución'
    'Contribuci�n' = 'Contribución'
    'Atribuci�n' = 'Atribución'
    'Soluci�n' = 'Solución'
    'Resoluci�n' = 'Resolución'
    'Evoluci�n' = 'Evolución'
    'Ejecuci�n' = 'Ejecución'
    'Perseguci�n' = 'Persecución'
    'Inclusi�n' = 'Inclusión'
    'Exclusi�n' = 'Exclusión'
    'Diluci�n' = 'Dilución'
    'Contaminaci�n' = 'Contaminación'
    'Poblaci�n' = 'Población'
    'Operaci�n' = 'Operación'
    'Condici�n' = 'Condición'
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
