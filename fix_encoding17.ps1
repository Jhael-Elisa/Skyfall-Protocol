$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = @{
    'Informaci�n' = 'Información'
    'A�ade' = 'Añade'
    'A�adir' = 'Añadir'
    'A�adido' = 'Añadido'
    'A�adida' = 'Añadida'
    'A�adidos' = 'Añadidos'
    'A�adidas' = 'Añadidas'
    'Se�al' = 'Señal'
    'Se�ales' = 'Señales'
    'Se�alar' = 'Señalar'
    'Se�alado' = 'Señalado'
    'Se�alada' = 'Señalada'
    'Ni�o' = 'Niño'
    'Ni�a' = 'Niña'
    'Ni�os' = 'Niños'
    'Ni�as' = 'Niñas'
    'Se�or' = 'Señor'
    'Se�ora' = 'Señora'
    'Se�ores' = 'Señores'
    'Se�oras' = 'Señoras'
    'Espa�ol' = 'Español'
    'Espa�ola' = 'Española'
    'Espa�oles' = 'Españoles'
    'Espa�olas' = 'Españolas'
    'A�o' = 'Año'
    'A�os' = 'Años'
    'Campa�a' = 'Campaña'
    'Campa�as' = 'Campañas'
    'Monta�a' = 'Montaña'
    'Monta�as' = 'Montañas'
    'Peque�o' = 'Pequeño'
    'Peque�a' = 'Pequeña'
    'Peque�os' = 'Pequeños'
    'Peque�as' = 'Pequeñas'
    'Extra�o' = 'Extraño'
    'Extra�a' = 'Extraña'
    'Extra�os' = 'Extraños'
    'Extra�as' = 'Extrañas'
    'Sue�o' = 'Sueño'
    'Sue�os' = 'Sueños'
    'Due�o' = 'Dueño'
    'Due�a' = 'Dueña'
    'Oto�o' = 'Otoño'
    'Primavera' = 'Primavera'
    'Verano' = 'Verano'
    'Invierno' = 'Invierno'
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
