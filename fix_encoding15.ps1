$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = @{
    '�LTIMO' = 'ÚLTIMO'
    '�LTIMA' = 'ÚLTIMA'
    '�NICO' = 'ÚNICO'
    '�NICA' = 'ÚNICA'
    '�REA' = 'ÁREA'
    '�RBOL' = 'ÁRBOL'
    '�NGULO' = 'ÁNGULO'
    '�PEX' = 'ÁPEX'
    '�XITO' = 'ÉXITO'
    '�XITOS' = 'ÉXITOS'
    '�NDICE' = 'ÍNDICE'
    '�NDICES' = 'ÍNDICES'
    '�PTIMO' = 'ÓPTIMO'
    '�PTIMA' = 'ÓPTIMA'
    '�TIL' = 'ÚTIL'
    '�TILES' = 'ÚTILES'
    'M�S' = 'MÁS'
    'M�XIMO' = 'MÁXIMO'
    'M�XIMA' = 'MÁXIMA'
    'P�GINA' = 'PÁGINA'
    'R�PIDO' = 'RÁPIDO'
    'R�PIDA' = 'RÁPIDA'
    'F�CIL' = 'FÁCIL'
    'F�CILES' = 'FÁCILES'
    'DIF�CIL' = 'DIFÍCIL'
    'DIF�CILES' = 'DIFÍCILES'
    'V�LIDO' = 'VÁLIDO'
    'V�LIDA' = 'VÁLIDA'
    'INV�LIDO' = 'INVÁLIDO'
    'INV�LIDA' = 'INVÁLIDA'
    'P�BLICO' = 'PÚBLICO'
    'P�BLICA' = 'PÚBLICA'
    'S�PTIMO' = 'SÉPTIMO'
    'S�PTIMA' = 'SÉPTIMA'
    'D�CIMO' = 'DÉCIMO'
    'D�CIMA' = 'DÉCIMA'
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
