# WebGL 테스트 앱을 GitHub Pages(gh-pages 브랜치)에 올린다(platform-services SPEC 11 배포).
# 빌드 결과 폴더를 gh-pages 브랜치의 루트로 통째로 바꾸고, 이력은 커밋 하나씩 쌓는다.
# 작업 폴더 ci-pages/ 에 gh-pages 워크트리를 두고 다시 쓴다. 저장소 설정 ▸ Pages ▸ 브랜치를 gh-pages 로 한 번 정한다.
#   ci/pages.ps1 -Source Builds/WebGL/PlatformTest          (GITHUB_TOKEN 필요, Contents 쓰기 권한)
#   ci/pages.ps1 -Source Builds/WebGL/PlatformTest -DryRun  (커밋까지만, 푸시하지 않음)
param(
    [Parameter(Mandatory = $true)][string]$Source,
    [string]$Repository = 'Frenil-client/unity-platform-services',
    [string]$Branch = 'gh-pages',
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path (Join-Path $Source 'index.html'))) {
    throw "WebGL 빌드가 없다: $Source/index.html"
}

$root = (Get-Location).Path
$worktree = Join-Path $root 'ci-pages'
$commit = (git rev-parse --short HEAD)

function Invoke-Git {
    git @args
    if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' ') 실패 ($LASTEXITCODE)" }
}

if (-not (Test-Path (Join-Path $worktree '.git'))) {
    git worktree prune
    git fetch --no-tags origin "+refs/heads/${Branch}:refs/remotes/origin/${Branch}" 2>$null
    if ($LASTEXITCODE -eq 0) {
        Invoke-Git worktree add -B $Branch $worktree "origin/$Branch"
    } else {
        # 처음 올릴 때: 이력이 없는 브랜치를 만든다.
        Invoke-Git worktree add --detach $worktree
        Push-Location $worktree
        Invoke-Git checkout --orphan $Branch
        Invoke-Git rm -rfq .
        Pop-Location
    }
}

Push-Location $worktree
try {
    # 이전 빌드를 지우고 새 빌드로 바꾼다(.git 은 남긴다).
    Get-ChildItem -Force | Where-Object { $_.Name -ne '.git' } | Remove-Item -Recurse -Force
    Copy-Item -Recurse -Force (Join-Path $root "$Source\*") .
    # Jekyll 이 밑줄로 시작하는 파일을 빼지 않게 한다.
    New-Item -ItemType File -Force '.nojekyll' | Out-Null

    Invoke-Git add -A
    git diff --cached --quiet
    if ($LASTEXITCODE -eq 0) {
        Write-Host 'Pages: 바뀐 것이 없다'
        exit 0
    }

    Invoke-Git -c user.name='Jenkins' -c user.email='jenkins@localhost' commit -q -m "WebGL 테스트 앱 ($commit)"
    if ($DryRun) {
        Write-Host "Pages: 커밋만 했다 ($worktree)"
        exit 0
    }

    if ([string]::IsNullOrEmpty($env:GITHUB_TOKEN)) { throw 'GITHUB_TOKEN 이 없다 (Jenkins Credentials github-release-token)' }
    Invoke-Git push -q "https://x-access-token:$($env:GITHUB_TOKEN)@github.com/$Repository.git" "HEAD:refs/heads/$Branch"
    $owner, $name = $Repository.Split('/')
    Write-Host "Pages: 올렸다 https://$($owner.ToLower()).github.io/$name/"
} finally {
    Pop-Location
}
exit 0
