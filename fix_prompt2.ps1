$content = Get-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Raw -Encoding UTF8
$content = $content -replace "_label\.text = pickable\s*\n\s*\?\s*'\"\"', '\"\"'\s*\n\s*:\s*itemName;", '_label.text = pickable ? $"<color=#{accent}>[E]</color> {itemName}" : itemName;'
Set-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Value $content -Encoding UTF8
Write-Host "Fixed InteractionPromptUI.cs"
