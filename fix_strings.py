import os
import re

def fix_csharp_file(filepath):
    with open(filepath, 'r', encoding='utf-8') as f:
        content = f.read()
    original = content
    content = re.sub(r'(\$"[^"]*)\n(\s*\([^"]*")', r'\1\\n\2', content)
    content = re.sub(r'(\$"[^"]*)\n(\s*\$"[^"]*")', r'\1\\n\2', content)
    content = re.sub(r'(=\s*\$"[^"]*)\n(\s*[^"]*")', r'\1\\n\2', content)
    content = re.sub(r'(\.text\s*=\s*\$"[^"]*)\n(\s*[^"]*")', r'\1\\n\2', content)
    content = re.sub(r'(return\s+\$"[^"]*)\n(\s*[^"]*")', r'\1\\n\2', content)
    content = re.sub(r'(Post\(\$"[^"]*)\n(\s*[^"]*")', r'\1\\n\2', content)
    content = re.sub(r'(Debug\.Log\(\$"[^"]*)\n(\s*[^"]*")', r'\1\\n\2', content)
    lines = content.split('\n')
    fixed_lines = []
    i = 0
    while i < len(lines):
        line = lines[i]
        if '$"' in line and line.count('"') % 2 == 1:
            combined = line
            j = i + 1
            while j < len(lines) and combined.count('"') % 2 == 1:
                combined += '\n' + lines[j]
                j += 1
            combined = combined.replace('\n', '\\n')
            fixed_lines.append(combined)
            i = j
        else:
            fixed_lines.append(line)
            i += 1
    content = '\n'.join(fixed_lines)
    if content != original:
        with open(filepath, 'w', encoding='utf-8') as f:
            f.write(content)
        return True
    return False

game_modes_path = r'Assets\01_Scripts\GameModes'
fixed_count = 0
for root, dirs, files in os.walk(game_modes_path):
    for file in files:
        if file.endswith('.cs'):
            filepath = os.path.join(root, file)
            if fix_csharp_file(filepath):
                fixed_count += 1
                print(f'Fixed: {filepath}')
print(f'Total files fixed: {fixed_count}')
