# Checks local resources, fragment links, unique IDs, and shared navigation.
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$siteRoot = Join-Path $projectRoot 'Documentation'
$pages = @(Get-ChildItem -LiteralPath $siteRoot -Filter '*.html' -File)
$problems = [Collections.Generic.List[string]]::new()
$htmlByPath = @{}
$idsByPath = @{}
$linkCount = 0

foreach ($page in $pages) {
    $html = [IO.File]::ReadAllText($page.FullName)
    $htmlByPath[$page.FullName] = $html
    $ids = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($match in [regex]::Matches($html, '(?i)\bid\s*=\s*["'']([^"'']+)["'']')) {
        $id = [Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
        if (-not $ids.Add($id)) { $problems.Add("Duplicate ID: $($page.Name)#$id") }
    }
    $idsByPath[$page.FullName] = $ids
}

foreach ($page in $pages) {
    $html = $htmlByPath[$page.FullName]
    foreach ($match in [regex]::Matches($html, '(?i)\b(?:href|src)\s*=\s*["'']([^"'']+)["'']')) {
        $target = [Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
        if ($target -match '^(?:[a-zA-Z][a-zA-Z0-9+.-]*:|//)') { continue }
        $linkCount++
        $parts = $target -split '#', 2
        $relative = [Uri]::UnescapeDataString(($parts[0] -split '\?', 2)[0])
        $targetPath = if ($relative) {
            [IO.Path]::GetFullPath((Join-Path $page.DirectoryName $relative))
        } else { $page.FullName }
        if (-not (Test-Path -LiteralPath $targetPath -PathType Leaf)) {
            $problems.Add("Missing target: $($page.Name) -> $target")
            continue
        }
        if ($parts.Count -gt 1 -and $parts[1] -and [IO.Path]::GetExtension($targetPath) -eq '.html') {
            $fragment = [Uri]::UnescapeDataString($parts[1])
            if (-not $idsByPath.ContainsKey($targetPath) -or -not $idsByPath[$targetPath].Contains($fragment)) {
                $problems.Add("Missing fragment: $($page.Name) -> $target")
            }
        }
    }
}

$navText = [IO.File]::ReadAllText((Join-Path $siteRoot 'assets/site.js'))
$navPages = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($match in [regex]::Matches($navText, '\["([^"]+\.html)"')) {
    $name = $match.Groups[1].Value
    if (-not $navPages.Add($name)) { $problems.Add("Duplicate navigation entry: $name") }
    if (-not (Test-Path -LiteralPath (Join-Path $siteRoot $name) -PathType Leaf)) {
        $problems.Add("Missing navigation target: $name")
    }
}
foreach ($page in $pages) {
    if (-not $navPages.Contains($page.Name)) { $problems.Add("Page absent from navigation: $($page.Name)") }
}

if ($problems.Count) {
    $problems | ForEach-Object { Write-Output $_ }
    exit 1
}
Write-Output "OK: $($pages.Count) HTML pages, $linkCount local resource/fragment links, $($navPages.Count) navigation entries."
