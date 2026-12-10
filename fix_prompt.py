content = open('Assets/01_Scripts/Interaction/InteractionPromptUI.cs', 'r', encoding='utf-8').read()
old = '?       \'\"\"', '\"' + '\r\n                  :\r\n                itemName;'
new = '? $\"<color=#{accent}>[E]</color> {itemName}\" : itemName;'
if old in content:
    content = content.replace(old, new)
    open('Assets/01_Scripts/Interaction/InteractionPromptUI.cs', 'w', encoding='utf-8').write(content)
    print('Fixed')
else:
    print('Pattern not found')
