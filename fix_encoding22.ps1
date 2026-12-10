$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'
$fixed = 0
$replacements = [System.Collections.Generic.Dictionary[string,string]]::new()
$replacements.Add('Aparici�n', 'Aparición')
$replacements.Add('aparici�n', 'aparición')
$replacements.Add('obst�culos', 'obstáculos')
$replacements.Add('obst�culo', 'obstáculo')
$replacements.Add('c�lculo', 'cálculo')
$replacements.Add('c�lculos', 'cálculos')
$replacements.Add('m�dico', 'médico')
$replacements.Add('m�dica', 'médica')
$replacements.Add('m�dicos', 'médicos')
$replacements.Add('m�dicas', 'médicas')
$replacements.Add('pol�tico', 'político')
$replacements.Add('pol�tica', 'política')
$replacements.Add('pol�ticos', 'políticos')
$replacements.Add('pol�ticas', 'políticas')
$replacements.Add('cr�tico', 'crítico')
$replacements.Add('cr�tica', 'crítica')
$replacements.Add('cr�ticos', 'críticos')
$replacements.Add('cr�ticas', 'críticas')
$replacements.Add('pr�ctico', 'práctico')
$replacements.Add('pr�ctica', 'práctica')
$replacements.Add('pr�cticos', 'prácticos')
$replacements.Add('pr�cticas', 'prácticas')
$replacements.Add('te�rico', 'teórico')
$replacements.Add('te�rica', 'teórica')
$replacements.Add('te�ricos', 'teóricos')
$replacements.Add('te�ricas', 'teóricas')
$replacements.Add('l�gico', 'lógico')
$replacements.Add('l�gica', 'lógica')
$replacements.Add('l�gicos', 'lógicos')
$replacements.Add('l�gicas', 'lógicas')
$replacements.Add('m�gico', 'mágico')
$replacements.Add('m�gica', 'mágica')
$replacements.Add('m�gicos', 'mágicos')
$replacements.Add('m�gicas', 'mágicas')
$replacements.Add('tr�gico', 'trágico')
$replacements.Add('tr�gica', 'trágica')
$replacements.Add('tr�gicos', 'trágicos')
$replacements.Add('tr�gicas', 'trágicas')
$replacements.Add('p�gico', 'págico')
$replacements.Add('p�gica', 'págica')
$replacements.Add('p�gicos', 'págicos')
$replacements.Add('p�gicas', 'págicas')
$replacements.Add('s�mbolo', 'símbolo')
$replacements.Add('s�mbolos', 'símbolos')
$replacements.Add('d�gito', 'dígito')
$replacements.Add('d�gitos', 'dígitos')
$replacements.Add('v�rtice', 'vértice')
$replacements.Add('v�rtices', 'vértices')
$replacements.Add('�ndice', 'índice')
$replacements.Add('�ndices', 'índices')
$replacements.Add('�pice', 'ápice')
$replacements.Add('�pices', 'ápices')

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
