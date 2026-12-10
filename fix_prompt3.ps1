$content = Get-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Raw -Encoding UTF8
$old = "_label.text = pickable`n                ?   '""', '""' `n                : itemName;"
$new = '_label.text = pickable ? $"<color=#{accent}>[E]</color> {itemName}" : itemName;'
$content = $content.Replace($old, $new)
Set-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Value $content -Encoding UTF8
Write-Host "Fixed"
