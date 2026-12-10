$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = @{
    'Aparici�n' = 'Aparición'
    'aparici�n' = 'aparición'
    'apariciones' = 'apariciones'
    'obst�culos' = 'obstáculos'
    'obst�culo' = 'obstáculo'
    'obst�culas' = 'obstáculos'
    'obst�cula' = 'obstáculo'
    'c�lculo' = 'cálculo'
    'c�lculos' = 'cálculos'
    'm�dico' = 'médico'
    'm�dica' = 'médica'
    'm�dicos' = 'médicos'
    'm�dicas' = 'médicas'
    'pol�tico' = 'político'
    'pol�tica' = 'política'
    'pol�ticos' = 'políticos'
    'pol�ticas' = 'políticas'
    'cr�tico' = 'crítico'
    'cr�tica' = 'crítica'
    'cr�ticos' = 'críticos'
    'cr�ticas' = 'críticas'
    'pr�ctico' = 'práctico'
    'pr�ctica' = 'práctica'
    'pr�cticos' = 'prácticos'
    'pr�cticas' = 'prácticas'
    'te�rico' = 'teórico'
    'te�rica' = 'teórica'
    'te�ricos' = 'teóricos'
    'te�ricas' = 'teóricas'
    'l�gico' = 'lógico'
    'l�gica' = 'lógica'
    'l�gicos' = 'lógicos'
    'l�gicas' = 'lógicas'
    'm�gico' = 'mágico'
    'm�gica' = 'mágica'
    'm�gicos' = 'mágicos'
    'm�gicas' = 'mágicas'
    'tr�gico' = 'trágico'
    'tr�gica' = 'trágica'
    'tr�gicos' = 'trágicos'
    'tr�gicas' = 'trágicas'
    'p�gico' = 'págico'
    'p�gica' = 'págica'
    'p�gicos' = 'págicos'
    'p�gicas' = 'págicas'
    's�mbolo' = 'símbolo'
    's�mbolos' = 'símbolos'
    's�mbola' = 'símbola'
    's�mbolas' = 'símbolas'
    'd�gito' = 'dígito'
    'd�gitos' = 'dígitos'
    'd�gita' = 'dígita'
    'd�gitas' = 'dígitas'
    'v�rtice' = 'vértice'
    'v�rtices' = 'vértices'
    '�ndice' = 'índice'
    '�ndices' = 'índices'
    'v�rtice' = 'vértice'
    '�pice' = 'ápice'
    '�pices' = 'ápices'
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
