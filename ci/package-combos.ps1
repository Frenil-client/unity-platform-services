# 카테고리 조합 컴파일(platform-services SPEC 11, 10.3 의 3번).
# 저장소 밖 게임 프로젝트처럼, 빈 Unity 프로젝트에 공통 패키지와 카테고리 하나만 설치해 컴파일되는지 본다.
# 패키지는 작업 폴더의 Packages/ 를 file: 경로로 설치한다(커밋 전 상태도 검사). Git 태그 설치는 사람이 10.3 절차로 한다.
# 조합 프로젝트는 ci-combos/<조합> 에 남겨 다음 실행이 Library 를 다시 쓴다. 로그는 ci-logs/combo-<조합>.log.
#   ci/package-combos.ps1                 모든 조합
#   ci/package-combos.ps1 -Combos ads,all 고른 조합만
param(
    [string[]]$Combos = @('auth', 'analytics', 'ads', 'purchase', 'cloudsave', 'achievements', 'content', 'content-addressables', 'all')
)

$ErrorActionPreference = 'Stop'

$unity = $env:UNITY_EXE
if ([string]::IsNullOrEmpty($unity)) {
    $unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe'
}
if (-not (Test-Path $unity)) {
    throw "Unity 실행 파일이 없다: $unity (UNITY_EXE 환경 변수로 지정)"
}

$root = (Get-Location).Path
$logDir = Join-Path $root 'ci-logs'
New-Item -ItemType Directory -Force $logDir | Out-Null

$core = 'com.frenil.platform-services'
$categories = 'auth', 'analytics', 'ads', 'purchase', 'cloudsave', 'achievements', 'content'
# 카테고리 하나에 SDK 패키지를 더한 조합. 제공사 어셈블리(versionDefines)가 SDK와 함께 컴파일되는지 본다.
$sdkCombos = @{ 'content-addressables' = @{ Category = 'content'; Registry = @{ 'com.unity.addressables' = '2.8.1' } } }

function Get-ComboPackages([string]$combo) {
    if ($combo -eq 'all') {
        return @($core) + ($categories | ForEach-Object { "$core.$_" }) + @("$core.testing")
    }
    if ($sdkCombos.ContainsKey($combo)) {
        return @($core, "$core.$($sdkCombos[$combo].Category)")
    }
    if ($categories -notcontains $combo) {
        throw "모르는 조합: $combo (가능: $($categories -join ', '), $($sdkCombos.Keys -join ', '), all)"
    }
    return @($core, "$core.$combo")
}

$failed = New-Object System.Collections.Generic.List[string]

foreach ($combo in $Combos) {
    $packages = Get-ComboPackages $combo
    $project = Join-Path $root "ci-combos\$combo"
    New-Item -ItemType Directory -Force (Join-Path $project 'Packages'), (Join-Path $project 'Assets') | Out-Null

    $dependencies = [ordered]@{}
    foreach ($package in $packages) {
        $dependencies[$package] = 'file:' + ((Join-Path $root "Packages\$package") -replace '\\', '/')
    }
    $dependencies['com.unity.test-framework'] = '1.6.0'
    $dependencies['com.unity.ugui'] = '2.0.0'
    if ($sdkCombos.ContainsKey($combo)) {
        foreach ($entry in $sdkCombos[$combo].Registry.GetEnumerator()) { $dependencies[$entry.Key] = $entry.Value }
    }
    $manifest = [ordered]@{ dependencies = $dependencies; testables = $packages }
    # Unity 는 BOM 이 붙은 manifest.json 을 읽지 못한다. PowerShell 5.1 의 -Encoding utf8 은 BOM 을 붙이므로 직접 쓴다.
    $json = $manifest | ConvertTo-Json -Depth 4
    [System.IO.File]::WriteAllText((Join-Path $project 'Packages\manifest.json'), $json, (New-Object System.Text.UTF8Encoding($false)))

    $log = Join-Path $logDir "combo-$combo.log"
    Write-Host "[$combo] $($packages -join ', ')"
    $arguments = @('-batchmode', '-nographics', '-quit', '-projectPath', "`"$project`"", '-logFile', "`"$log`"")
    # -Wait 는 Unity 가 남기는 자식 프로세스(라이선스 클라이언트)까지 기다려 끝나지 않는다. Unity 본체만 기다린다.
    $process = Start-Process -FilePath $unity -ArgumentList $arguments -NoNewWindow -PassThru
    # 핸들을 먼저 잡아 두지 않으면 끝난 뒤 ExitCode 가 비어 나온다.
    $null = $process.Handle
    $process.WaitForExit()

    # 컴파일 오류가 있으면 Unity 는 -quit 대신 오류 종료 코드를 낸다. 로그의 CS 오류도 함께 본다.
    $errors = @(Select-String -Path $log -Pattern 'error CS\d+' | Select-Object -ExpandProperty Line -Unique)
    if ($process.ExitCode -ne 0 -or $errors.Count -gt 0) {
        Write-Host "[$combo] 실패 (종료 코드 $($process.ExitCode), CS 오류 $($errors.Count)건)"
        $errors | Select-Object -First 20 | ForEach-Object { Write-Host "  $_" }
        $failed.Add($combo)
    } else {
        Write-Host "[$combo] 통과"
    }
}

if ($failed.Count -gt 0) {
    Write-Host "카테고리 조합 컴파일 실패: $($failed -join ', ')"
    exit 1
}

Write-Host '카테고리 조합 컴파일 통과'
exit 0
