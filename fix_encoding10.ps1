$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = @{
    'Espec�ficos' = 'Específicos'
    'Espec�fico' = 'Específico'
    'est� ' = 'está '
    'est�n' = 'están'
    'est�s' = 'estás'
    'est�' = 'está'
    'est�ndar' = 'estándar'
    'autom�ticamente' = 'automáticamente'
    'autom�tico' = 'automático'
    'autom�tica' = 'automática'
    'c�digo' = 'código'
    'opci�n' = 'opción'
    'conexi�n' = 'conexión'
    'selecci�n' = 'selección'
    'direcci�n' = 'dirección'
    'protecci�n' = 'protección'
    'reaparici�n' = 'reaparición'
    'eliminaci�n' = 'eliminación'
    'puntuaci�n' = 'puntuación'
    'configuraci�n' = 'configuración'
    'inicializaci�n' = 'inicialización'
    'espec�fica' = 'específica'
    'espec�ficos' = 'específicos'
    'espec�fico' = 'específico'
    'eliminaci�n' = 'eliminación'
    'posici�n' = 'posición'
    'rotaci�n' = 'rotación'
    'aceleraci�n' = 'aceleración'
    'velocidad' = 'velocidad'
    'generaci�n' = 'generación'
    'creaci�n' = 'creación'
    'construcci�n' = 'construcción'
    'instrucci�n' = 'instrucción'
    'producci�n' = 'producción'
    'introducci�n' = 'introducción'
    'decis�n' = 'decisión'
    'visi�n' = 'visión'
    'misi�n' = 'misión'
    'versi�n' = 'versión'
    'regi�n' = 'región'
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
    'ejecuci�n' = 'ejecución'
    'persecuti�n' = 'persecución'
    'inclusi�n' = 'inclusión'
    'exclusi�n' = 'exclusión'
    'diluci�n' = 'dilución'
    'contaminaci�n' = 'contaminación'
    '�BANDERA' = '¡BANDERA'
    '�' = '¡'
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
