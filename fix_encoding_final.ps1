$replacements = New-Object 'System.Collections.Generic.Dictionary[string,string]'

$replacements.Add('á	é',
$replacements.Add('é	å',
$replacements.Add('í	ë',
$replacements.Add('ó	õ',
$replacements.Add('Ó	Ù',
$replacements.Add('À	Á',
$replacements.Add('ã	ä',
$replacements.Add('Ð	Ò',
$replacements.Add('Ô	Ó',
$replacements.Add('å	æ',
$replacements.Add('ë	ì',
$replacements.Add('Ï	Ë',
$replacements.Add('Ä	Å',
$replacements.Add('ç	è',
$replacements.Add('ö	÷',
$replacements.Add('ù	ú',
$replacements.Add('ú	û',
$replacements.Add('ÿ	ý',
$replacements.Add('ê	ë',
$replacements.Add('î	ð',
$replacements.Add('ð	ó',
$replacements.Add('ô	ô',
$replacements.Add('õ	õ',
$replacements.Add('ö	ù',
$replacements.Add('û	ý',
$replacements.Add('ü	ý',
$replacements.Add('ý	ý',
$replacements.Add('þ	ý',
$replacements.Add('ÿ	ý',
$replacements.Add('À	À',
$replacements.Add('Ã	Ä',
$replacements.Add('Ä	Å',
$replacements.Add('Å	Æ',
$replacements.Add('Æ	É',
$replacements.Add('Ç	Ë',
$replacements.Add('È	É',
$replacements.Add('É	Ë',
$replacements.Add('Ê	Í',
$replacements.Add('Ë	Ð',
$replacements.Add('Ñ	Ó',
$replacements.Add('Ò	Ö',
$replacements.Add('Ó	Ù',
$replacements.Add('Ô	Ù',
$replacements.Add('Õ	Ù',
$replacements.Add('Ö	Ù',
$replacements.Add('×	Ù',
$replacements.Add('Ø	Ù',
$replacements.Add('Ù	Ù',
$replacements.Add('Ú	Ù',
$replacements.Add('Û	Ù',
$replacements.Add('Ü	Ù',
$replacements.Add('Ý	Ù',
$replacements.Add('Þ	Ù',
$replacements.Add('ß	Ù',
$replacements.Add('à	é',
$replacements.Add('á	é',
$replacements.Add('â	é',
$replacements.Add('ã	é',
$replacements.Add('ä	é',
$replacements.Add('å	é',
$replacements.Add('æ	é',
$replacements.Add('ç	é',
$replacements.Add('è	é',
$replacements.Add('é	é',
$replacements.Add('ê	é',
$replacements.Add('ë	é',
$replacements.Add('ì	é',
$replacements.Add('ð#é'

$files = Get-ChildItem 'C:\6toSEM\GAME\Skyfall Protocol\Assets\01_Scripts' -Recurse -Filter '*.cs'

$fixed = 0

foreach ($file in $files) {
    $content = Get-Content $file.FullName -Raw
    $original = $content
    foreach ($pair in $replacements.GetEnumerator()) {
	    $content = $content.Replace($pair.Key, $pair.Value)
    }
    $content = $content.Replace('�, 'è')
    if ($content -ne $original) {
        Set-Content -Path $file.FullName -Value $content -Encoding UTF8
        $fixed++
        Write-Host "Fixed: $($file.FullName)"
    }
}

Write-Host "Total files fixed: $fixed"