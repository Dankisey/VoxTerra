# Run from any directory: powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Documentation/check-agent-docs.ps1
$ErrorActionPreference = 'Stop'
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$docProblems = [System.Collections.Generic.List[string]]::new()
$docFiles = [System.Collections.Generic.List[string]]::new()
$docPairCount = 0

function Read-Doc([string] $docPath) {
    return [System.IO.File]::ReadAllText($docPath).Replace("`r`n", "`n").Trim()
}

function Normalize-Doc([string] $docText) {
    return $docText.Replace('.codex', '.agent').Replace('.claude', '.agent').Replace('AGENTS.md', 'ROOT.md').Replace('CLAUDE.md', 'ROOT.md')
}

function Compare-Docs([string] $codexPath, [string] $claudePath) {
    $script:docPairCount++
    if (-not (Test-Path -LiteralPath $claudePath -PathType Leaf)) {
        $script:docProblems.Add("Missing mirror: $claudePath")
        return
    }
    if ((Normalize-Doc (Read-Doc $codexPath)) -cne (Normalize-Doc (Read-Doc $claudePath))) {
        $script:docProblems.Add("Mirror differs: $codexPath")
    }
}

$codexDir = Join-Path $projectRoot '.codex'
$claudeDir = Join-Path $projectRoot '.claude'
$codexRelativeFiles = [System.Collections.Generic.HashSet[string]]::new()
foreach ($docFolder in @('rules', 'pitfalls', 'docs', 'decisions')) {
    $docFolderPath = Join-Path $codexDir $docFolder
    foreach ($doc in (Get-ChildItem -LiteralPath $docFolderPath -Filter '*.md' -File -Recurse)) {
        $relativeDoc = $doc.FullName.Substring($codexDir.Length + 1)
        [void] $codexRelativeFiles.Add($relativeDoc)
        Compare-Docs $doc.FullName (Join-Path $claudeDir $relativeDoc)
        $docFiles.Add($doc.FullName)
        $docFiles.Add((Join-Path $claudeDir $relativeDoc))
    }
    foreach ($doc in (Get-ChildItem -LiteralPath (Join-Path $claudeDir $docFolder) -Filter '*.md' -File -Recurse)) {
        $relativeDoc = $doc.FullName.Substring($claudeDir.Length + 1)
        if (-not $codexRelativeFiles.Contains($relativeDoc)) {
            $docProblems.Add("Missing mirror: $($doc.FullName)")
        }
    }
}
Compare-Docs (Join-Path $codexDir 'decisions.md') (Join-Path $claudeDir 'decisions.md')
$docFiles.Add((Join-Path $codexDir 'decisions.md'))
$docFiles.Add((Join-Path $claudeDir 'decisions.md'))

$codexRootPath = Join-Path $projectRoot 'AGENTS.md'
$claudeRootPath = Join-Path $projectRoot 'CLAUDE.md'
$codexRootText = Normalize-Doc (Read-Doc $codexRootPath)
$claudeRootText = Normalize-Doc (Read-Doc $claudeRootPath)
# These paragraphs intentionally describe different clients. All shared paragraphs must match.
$codexRootText = $codexRootText.Replace('Инструкции Codex для CubePG.', 'Инструкции агента для CubePG.')
$claudeRootText = $claudeRootText.Replace('Инструкции Claude Code для CubePG.', 'Инструкции агента для CubePG.')
$codexLoading = 'Codex не подгружает frontmatter paths автоматически. Перед правкой прочитай все правила для затронутых областей; точные шаблоны файлов указаны в начале каждого правила. Таблица — маршрут чтения, включая работу с ассетами и инструментами.'
$claudeLoading = 'Claude Code подгружает .agent/rules по frontmatter paths. Перед правкой убедись, что прочитаны все правила затронутых областей; для обсуждений и задач без открытия подходящего файла прочитай их явно по таблице. Точные шаблоны файлов указаны в начале каждого правила.'
$codexRootText = $codexRootText.Replace($codexLoading, '<RULE_LOADING>').Replace('и соответствующую памятку Claude.', 'и соответствующую памятку другого агента.')
$claudeRootText = $claudeRootText.Replace($claudeLoading, '<RULE_LOADING>').Replace('и соответствующую памятку Codex.', 'и соответствующую памятку другого агента.')
if (-not $codexRootText.Contains('<RULE_LOADING>') -or -not $claudeRootText.Contains('<RULE_LOADING>')) {
    $docProblems.Add('Root loading instructions changed: review both clients and update explicit normalization.')
}
if ($codexRootText -cne $claudeRootText) { $docProblems.Add('Root shared instructions differ.') }
$docPairCount++
$docFiles.Add($codexRootPath)
$docFiles.Add($claudeRootPath)
$docFiles.Add((Join-Path $codexDir 'README.md'))
$docFiles.Add((Join-Path $claudeDir 'README.md'))
$codexReadme = Normalize-Doc (Read-Doc (Join-Path $codexDir 'README.md'))
$claudeReadme = Normalize-Doc (Read-Doc (Join-Path $claudeDir 'README.md'))
$codexReadme = $codexReadme.Replace('для Codex', 'для агента').Replace('Codex читает тематические rules явно по таблице областей; frontmatter paths не обеспечивает автозагрузку.', '<RULE_LOADING>')
$claudeReadme = $claudeReadme.Replace('для Claude Code', 'для агента').Replace('Claude Code подгружает rules по frontmatter paths. Для обсуждений и задач без открытия подходящего файла прочитай правила явно по таблице областей.', '<RULE_LOADING>')
if ($codexReadme -cne $claudeReadme) { $docProblems.Add('README shared instructions differ.') }
$docPairCount++

$ruleCount = 0
foreach ($doc in (Get-ChildItem -LiteralPath (Join-Path $codexDir 'rules') -Filter '*.md' -File)) {
    $ruleText = Read-Doc $doc.FullName
    if ($ruleText -notmatch '(?s)^---\npaths:.*?\n---\n') {
        $docProblems.Add("Rule without paths: $($doc.Name)")
    }
    foreach ($rootPath in @($codexRootPath, $claudeRootPath)) {
        if ((Read-Doc $rootPath) -notmatch [regex]::Escape("rules/$($doc.Name)")) {
            $docProblems.Add("Rule absent from root index: $rootPath -> $($doc.Name)")
        }
    }
    $ruleCount++
}

$linkCount = 0
foreach ($docPath in $docFiles) {
    if (-not (Test-Path -LiteralPath $docPath -PathType Leaf)) { continue }
    $docText = Read-Doc $docPath
    # Examples in code fences are not document links.
    $docText = [regex]::Replace($docText, '(?ms)^```[^\n]*\n.*?^```[^\n]*$', '')
    foreach ($match in [regex]::Matches($docText, '(?<!!)\[[^\]\r\n]+\]\(([^)\r\n]+)\)')) {
        $target = $match.Groups[1].Value.Trim().Trim('<', '>')
        if ($target -match '^(?:[a-zA-Z][a-zA-Z0-9+.-]*:|#)') { continue }
        $target = [uri]::UnescapeDataString(($target -split '#', 2)[0])
        if (-not $target) { continue }
        $linkCount++
        $linkPath = Join-Path (Split-Path -Parent $docPath) $target
        if (-not (Test-Path -LiteralPath $linkPath)) {
            $docProblems.Add("Broken link: $docPath -> $target")
        }
    }
}

if ($docProblems.Count -gt 0) {
    $docProblems | ForEach-Object { Write-Output $_ }
    exit 1
}
Write-Output "OK: $docPairCount mirror pairs, $ruleCount indexed rules, $linkCount local Markdown links."
Write-Output 'Client hooks/settings and semantic correctness require separate review.'
