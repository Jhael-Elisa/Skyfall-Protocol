$content = Get-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Raw -Encoding UTF8
$content = $content.Replace("'""', '""'", '$"<color=#{accent}>[E]</color> {itemName}"')
Set-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Value $content -Encoding UTF8
Write-Host "Fixed InteractionPromptUI.cs"
