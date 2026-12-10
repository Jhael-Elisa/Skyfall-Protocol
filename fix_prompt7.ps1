$content = Get-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Raw -Encoding UTF8
# The exact bytes we want to replace
# Position 3610: ? followed by spaces then quote-quote-quote comma quote-quote space CRLF spaces colon spaces itemName;
# Let us just do a direct string replacement with the exact content
$pattern = [char]63 + "       " + [char]39 + [char]34 + [char]34 + [char]39 + ", " + [char]39 + [char]34 + [char]39 + "`r`n                  :`r`n                itemName;"
$replacement = "? `$\"<color=`#{accent}>[E]</color> {itemName}`\" : itemName;"
$content = $content.Replace($pattern, $replacement)
Set-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Value $content -Encoding UTF8
Write-Host "Fixed"
