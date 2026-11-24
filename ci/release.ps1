# 패키지 릴리스(platform-services SPEC 10.1, 11). 태그 빌드에서 앞 단계가 모두 통과한 뒤 부른다.
#   1. 태그(vX.Y.Z)와 모든 platform-services 패키지의 package.json 버전이 같은지
#   2. 패키지마다 CHANGELOG 에 그 버전 절이 있고 "미출시"가 아닌지
#   3. 1·2 가 맞으면 GitHub 릴리스를 만들고(본문은 CHANGELOG 의 그 버전 절) 산출물을 붙인다
# -CheckOnly 는 3 을 하지 않는다(태그를 붙이기 전에 로컬에서 확인할 때).
#   ci/release.ps1 -Tag v0.1.0 -CheckOnly
#   ci/release.ps1 -Tag v0.1.0 -Assets ci-logs/PlatformTest-Windows.zip,Builds/Android/PlatformTest.apk   (GITHUB_TOKEN 필요)
param(
    [Parameter(Mandatory = $true)][string]$Tag,
    [string[]]$Assets = @(),
    [string]$Repository = 'Frenil-client/unity-platform-services',
    [switch]$CheckOnly
)

$ErrorActionPreference = 'Stop'
$failures = New-Object System.Collections.Generic.List[string]

if ($Tag -notmatch '^v(\d+\.\d+\.\d+)$') {
    throw "태그 형식이 vX.Y.Z 가 아니다: $Tag"
}
$version = $Matches[1]

$packages = Get-ChildItem -Directory 'Packages' | Where-Object { $_.Name -like 'com.frenil.platform-services*' } | Sort-Object Name
$notes = New-Object System.Text.StringBuilder

foreach ($package in $packages) {
    $json = Get-Content (Join-Path $package.FullName 'package.json') -Raw -Encoding utf8 | ConvertFrom-Json
    if ($json.version -ne $version) {
        $failures.Add("$($package.Name): package.json 버전 $($json.version) (태그 $version)")
    }

    $changelogPath = Join-Path $package.FullName 'CHANGELOG.md'
    if (-not (Test-Path $changelogPath)) {
        $failures.Add("$($package.Name): CHANGELOG.md 없음")
        continue
    }
    $lines = Get-Content $changelogPath -Encoding utf8
    $start = -1
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match "^## \[$([regex]::Escape($version))\]") { $start = $i; break }
    }
    if ($start -lt 0) {
        $failures.Add("$($package.Name): CHANGELOG 에 [$version] 절 없음")
        continue
    }
    if ($lines[$start] -match '미출시') {
        $failures.Add("$($package.Name): CHANGELOG [$version] 이 아직 '미출시' (날짜로 바꾼다)")
    }
    $end = $lines.Count
    for ($i = $start + 1; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '^## ') { $end = $i; break }
    }
    [void]$notes.AppendLine("## $($package.Name)")
    for ($i = $start + 1; $i -lt $end; $i++) {
        # 절 제목을 한 단계 내려 패키지 제목 아래에 둔다.
        [void]$notes.AppendLine(($lines[$i] -replace '^### ', '#### '))
    }
}

foreach ($asset in $Assets) {
    if (-not (Test-Path $asset)) { $failures.Add("산출물 없음: $asset") }
}

if ($failures.Count -gt 0) {
    $failures | ForEach-Object { Write-Host "[실패] $_" }
    Write-Host "릴리스 검사 실패 $($failures.Count)건"
    exit 1
}
Write-Host "릴리스 검사 통과: $Tag, 패키지 $($packages.Count)개"

if ($CheckOnly) { exit 0 }

if ([string]::IsNullOrEmpty($env:GITHUB_TOKEN)) {
    throw 'GITHUB_TOKEN 이 없다 (Jenkins Credentials github-release-token)'
}
$headers = @{
    Authorization          = "Bearer $env:GITHUB_TOKEN"
    Accept                 = 'application/vnd.github+json'
    'X-GitHub-Api-Version' = '2022-11-28'
}

$body = @{
    tag_name   = $Tag
    name       = $Tag
    body       = $notes.ToString()
    draft      = $false
    prerelease = $version.StartsWith('0.')
} | ConvertTo-Json
$release = Invoke-RestMethod -Method Post -Uri "https://api.github.com/repos/$Repository/releases" -Headers $headers `
    -ContentType 'application/json; charset=utf-8' -Body ([System.Text.Encoding]::UTF8.GetBytes($body))
Write-Host "릴리스 만듦: $($release.html_url)"

foreach ($asset in $Assets) {
    $name = Split-Path $asset -Leaf
    $uploadUri = ($release.upload_url -replace '\{.*\}$', '') + '?name=' + [uri]::EscapeDataString($name)
    Invoke-RestMethod -Method Post -Uri $uploadUri -Headers $headers -ContentType 'application/octet-stream' -InFile $asset | Out-Null
    Write-Host "산출물 붙임: $name ($([math]::Round((Get-Item $asset).Length / 1MB, 1)) MB)"
}

exit 0
