$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = @{
    'm�s' = 'más'
    'aqu�' = 'aquí'
    'notificaci�n' = 'notificación'
    'M�todos' = 'Métodos'
    'p�blicos' = 'públicos'
    'p�blicas' = 'públicas'
    'p�blico' = 'público'
    'p�blica' = 'pública'
    'privado' = 'privado'
    'privada' = 'privada'
    'privados' = 'privados'
    'privadas' = 'privadas'
    'protegido' = 'protegido'
    'protegida' = 'protegida'
    'protegidos' = 'protegidos'
    'protegidas' = 'protegidas'
    'interno' = 'interno'
    'interna' = 'interna'
    'internos' = 'internos'
    'internas' = 'internas'
    'est�tico' = 'estático'
    'est�tica' = 'estática'
    'est�ticos' = 'estáticos'
    'est�ticas' = 'estáticas'
    'virtual' = 'virtual'
    'override' = 'override'
    'abstract' = 'abstract'
    'sellado' = 'sellado'
    'sellada' = 'sellada'
    'readonly' = 'readonly'
    'constante' = 'constante'
    'constantes' = 'constantes'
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
