$ErrorActionPreference = 'Stop'
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$rootPath = Join-Path $projectRoot 'AGENTS.md'
$agentDir = Join-Path $projectRoot '.agents'
$rulesDir = Join-Path $agentDir 'rules'
$docProblems = [System.Collections.Generic.List[string]]::new()
$rootLinks = [System.Collections.Generic.HashSet[string]]::new()
$anchors = @{}

function Read-Doc([string] $docPath) {
    $text = [System.IO.File]::ReadAllText($docPath).Replace("`r`n", "`n").Trim()
    return [regex]::Replace($text, '(?ms)^```[^\n]*\n.*?^```[^\n]*$', '')
}

function Test-DocAnchor([string] $path, [string] $fragment) {
    if (-not $anchors.ContainsKey($path)) {
        $text = Read-Doc $path
        $ids = [System.Collections.Generic.HashSet[string]]::new()
        foreach ($match in [regex]::Matches($text, '(?i)<a\s+id="([^"]+)"')) {
            [void] $ids.Add($match.Groups[1].Value)
        }
        # The guides use explicit IDs and GitHub-style links to plain Markdown headings.
        $headings = [System.Collections.Generic.HashSet[string]]::new()
        foreach ($match in [regex]::Matches($text, '(?m)^#{1,6} +(.+)$')) {
            $title = $match.Groups[1].Value.Trim().ToLowerInvariant()
            $slug = ($title -replace '[^\p{L}\p{M}\p{N}_ -]', '').Replace(' ', '-')
            $id = $slug
            $suffix = 0
            while (-not $headings.Add($id)) {
                $suffix++
                $id = "$slug-$suffix"
            }
            [void] $ids.Add($id)
        }
        $anchors[$path] = $ids
    }
    return $anchors[$path].Contains($fragment)
}

$docFiles = @($rootPath, (Join-Path $projectRoot 'README.md'))
$docFiles += (Get-ChildItem -LiteralPath $agentDir -Filter '*.md' -File -Recurse -Force).FullName
$linkCount = 0
foreach ($docPath in $docFiles) {
    $docText = Read-Doc $docPath
    foreach ($match in [regex]::Matches($docText, '\[[^\]\r\n]*\]\(([^)\r\n]+)\)')) {
        $target = $match.Groups[1].Value.Trim().Trim('<', '>')
        if ($target -match '^[a-zA-Z][a-zA-Z0-9+.-]*:') { continue }
        $linkCount++
        $parts = $target -split '#', 2
        $linkPath = $docPath
        if ($parts[0]) {
            $relative = [uri]::UnescapeDataString($parts[0])
            $linkPath = [System.IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $docPath) $relative))
        }
        if (-not (Test-Path -LiteralPath $linkPath)) {
            $docProblems.Add("Broken link: $docPath -> $target")
            continue
        }
        if ($docPath -eq $rootPath) {
            [void] $rootLinks.Add($linkPath)
        }
        if ($parts[1] -and $linkPath -like '*.md') {
            if (-not (Test-DocAnchor $linkPath ([uri]::UnescapeDataString($parts[1])))) {
                $docProblems.Add("Missing anchor: $docPath -> $target")
            }
        }
    }
}

$ruleCount = 0
foreach ($doc in (Get-ChildItem -LiteralPath $rulesDir -Filter '*.md' -File -Recurse -Force)) {
    if ((Read-Doc $doc.FullName) -notmatch '(?s)^---\npaths:\s*(?:\[\s*|-\s+)\S.+?\n---\n') {
        $docProblems.Add("Rule without paths: $($doc.FullName)")
    }
    if (-not $rootLinks.Contains($doc.FullName)) {
        $docProblems.Add("Rule absent from AGENTS.md: $($doc.FullName)")
    }
    $ruleCount++
}

if ($docProblems.Count -gt 0) {
    $docProblems | ForEach-Object { Write-Output $_ }
    exit 1
}
Write-Output "OK: $($docFiles.Count) Markdown files, $ruleCount indexed rules, $linkCount local links checked."
