$content = Get-Content "Assets\01_Scripts\Player\Animation\PlayerSlideGrounding.cs" -Raw -Encoding UTF8
$search = "[SerializeField, Min(1f)] private float releaseResponse = 32f;"
$idx = $content.IndexOf($search)
if ($idx -ge 0) {
    $insertPos = $idx + $search.Length
    $newField = "`n        [Tooltip(`"Capas que cuentan como suelo. La capa del propio personaje se excluye automáticamente.`")]`n        [SerializeField] private LayerMask groundMask = -1;"
    $newContent = $content.Substring(0, $insertPos) + $newField + $content.Substring($insertPos)
    Set-Content "Assets\01_Scripts\Player\Animation\PlayerSlideGrounding.cs" -Value $newContent -Encoding UTF8
    Write-Host "Added groundMask field"
}
