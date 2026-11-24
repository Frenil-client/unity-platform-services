# 저장소 안 패키지의 샘플(package.json "samples")을 Package Manager 가져오기와 같은 자리에 복사한다.
#   Packages/<패키지>/Samples~/<폴더>  →  Assets/Samples/<패키지 displayName>/<version>/<샘플 displayName>
# 원본은 Samples~ 하나이고, 가져온 사본은 git에 올리지 않는다(.gitignore). Unity를 켜기 전에 불러야 빌드가 사본을 본다.
#   -Refresh: 사본이 있어도 지우고 다시 복사한다(CI). 없으면 사본이 없을 때만 복사한다(에디터에서 고친 사본을 덮지 않는다).
param([switch]$Refresh)

$ErrorActionPreference = 'Stop'
$project = (Get-Location).Path

foreach ($manifest in Get-ChildItem (Join-Path $project 'Packages') -Filter package.json -Recurse -Depth 1) {
    $package = Get-Content -Raw -Encoding UTF8 $manifest.FullName | ConvertFrom-Json
    if ($null -eq $package.samples) { continue }

    foreach ($sample in $package.samples) {
        $source = Join-Path $manifest.DirectoryName $sample.path
        $target = Join-Path $project "Assets/Samples/$($package.displayName)/$($package.version)/$($sample.displayName)"
        if (-not (Test-Path $source)) { throw "샘플 원본이 없다: $source" }

        if (Test-Path $target) {
            if (-not $Refresh) { Write-Host "샘플 사본 있음: $target"; continue }
            Remove-Item -Recurse -Force $target
        }

        New-Item -ItemType Directory -Force $target | Out-Null
        Copy-Item -Recurse -Force (Join-Path $source '*') $target
        Write-Host "샘플 복사: $($sample.path) → $target"
    }
}