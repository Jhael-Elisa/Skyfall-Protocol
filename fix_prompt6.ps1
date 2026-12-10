$content = Get-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Raw -Encoding UTF8
$old = "?       '""", '""`r`n                  :`r`n                itemName;"
$new = "`$"<color=`#{accent}>[E]</color> {itemName}`" : itemName;"
$content = $content.Replace($old, $new)
Set-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Value $content -Encoding UTF8
Write-Host "Fixed"
