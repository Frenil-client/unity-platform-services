# 빌드 결과 알림(platform-services SPEC 11). Discord Webhook 으로 한 번 보낸다.
# 주소는 Jenkins Credentials(discord-webhook) 에서 DISCORD_WEBHOOK_URL 로 받는다. 없으면 알리지 않고 0 으로 끝난다.
# 알림 실패가 빌드 결과를 바꾸지 않게 오류도 0 으로 끝난다.
#   ci/notify.ps1 -Result SUCCESS -Title 'platform-services #12' -Url $env:BUILD_URL -Stages '테스트 통과','조합 통과'
param(
    [Parameter(Mandatory = $true)][string]$Result,
    [Parameter(Mandatory = $true)][string]$Title,
    [string]$Url = '',
    [string[]]$Stages = @()
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrEmpty($env:DISCORD_WEBHOOK_URL)) {
    Write-Host '알림 건너뜀 (DISCORD_WEBHOOK_URL 없음)'
    exit 0
}

try {
    $commit = (git log -1 --format='%h %s' 2>$null)
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add("커밋: $commit")
    foreach ($stage in $Stages) { $lines.Add("- $stage") }

    # 만든 산출물의 크기(빌드 종류: 개발 빌드).
    $artifacts = @(Get-ChildItem -Path 'Builds/Android/*.apk', 'ci-logs/*-Windows.zip', 'ci-logs/*-WebGL.zip' -ErrorAction SilentlyContinue)
    foreach ($file in $artifacts) {
        $lines.Add("산출물 $($file.Name): $([math]::Round($file.Length / 1MB, 1)) MB")
    }

    $color = switch ($Result) { 'SUCCESS' { 0x2ECC71 } 'UNSTABLE' { 0xF1C40F } default { 0xE74C3C } }
    $payload = @{
        embeds = @(@{
            title       = "$Title - $Result"
            url         = $Url
            description = ($lines -join "`n")
            color       = $color
        })
    } | ConvertTo-Json -Depth 4

    Invoke-RestMethod -Method Post -Uri $env:DISCORD_WEBHOOK_URL -ContentType 'application/json; charset=utf-8' `
        -Body ([System.Text.Encoding]::UTF8.GetBytes($payload)) | Out-Null
    Write-Host '알림 보냄'
} catch {
    Write-Host "알림 실패: $($_.Exception.Message)"
}
exit 0
