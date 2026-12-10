$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = @{
    'dise�o' = 'diseño'
    'dise�os' = 'diseños'
    'se�al' = 'señal'
    'se�ales' = 'señales'
    'se�alar' = 'señalar'
    'se�alado' = 'señalado'
    'se�alada' = 'señalada'
    'ni�o' = 'niño'
    'ni�a' = 'niña'
    'ni�os' = 'niños'
    'ni�as' = 'niñas'
    'se�or' = 'señor'
    'se�ora' = 'señora'
    'se�ores' = 'señores'
    'se�oras' = 'señoras'
    'espa�ol' = 'español'
    'espa�ola' = 'española'
    'espa�oles' = 'españoles'
    'espa�olas' = 'españolas'
    'a�o' = 'año'
    'a�os' = 'años'
    'campa�a' = 'campaña'
    'campa�as' = 'campañas'
    'monta�a' = 'montaña'
    'monta�as' = 'montañas'
    'peque�o' = 'pequeño'
    'peque�a' = 'pequeña'
    'peque�os' = 'pequeños'
    'peque�as' = 'pequeñas'
    'extra�o' = 'extraño'
    'extra�a' = 'extraña'
    'extra�os' = 'extraños'
    'extra�as' = 'extrañas'
    'sue�o' = 'sueño'
    'sue�os' = 'sueños'
    'due�o' = 'dueño'
    'due�a' = 'dueña'
    'oto�o' = 'otoño'
    'ma�ana' = 'mañana'
    'ma�anas' = 'mañanas'
    'ca�a' = 'caña'
    'ca�as' = 'cañas'
    'pi�a' = 'piña'
    'pi�as' = 'piñas'
    'mo�o' = 'moño'
    'mo�os' = 'moños'
    'ba�o' = 'baño'
    'ba�os' = 'baños'
    'da�o' = 'daño'
    'da�os' = 'daños'
    'te�ido' = 'tejido'
    'te�ida' = 'tejida'
    'te�idos' = 'tejidos'
    'te�idas' = 'tejidas'
    'caucho' = 'caucho'
    'caucha' = 'caucha'
    'gru�ido' = 'gruñido'
    'gru�ida' = 'gruñida'
    'gru�idos' = 'gruñidos'
    'gru�idas' = 'gruñidas'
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
