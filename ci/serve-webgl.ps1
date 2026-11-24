# WebGL 빌드를 로컬에서 열어 보는 정적 웹 서버. file:// 로는 Unity WebGL 이 열리지 않는다.
#   ci/serve-webgl.ps1                       Builds/WebGL/PlatformTest 를 http://localhost:8765/ 로
#   ci/serve-webgl.ps1 -Root <폴더> -Port 9000
# 끝낼 때는 창에서 Ctrl+C.
param(
    [string]$Root = 'Builds/WebGL/PlatformTest',
    [int]$Port = 8765
)

$Root = (Resolve-Path $Root).Path
if (-not (Test-Path (Join-Path $Root 'index.html'))) { throw "WebGL 빌드가 없다: $Root" }

$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$Port/")
$listener.Start()
Write-Host "http://localhost:$Port/ ($Root)"
$types = @{ '.html' = 'text/html'; '.js' = 'application/javascript'; '.css' = 'text/css'; '.png' = 'image/png'; '.ico' = 'image/x-icon'; '.json' = 'application/json'; '.wasm' = 'application/wasm' }
try {
    while ($listener.IsListening) {
        $context = $listener.GetContext()
        $path = [Uri]::UnescapeDataString($context.Request.Url.AbsolutePath.TrimStart('/'))
        if ($path -eq '') { $path = 'index.html' }
        $file = Join-Path $Root $path
        if ((Test-Path $file -PathType Leaf) -and ([IO.Path]::GetFullPath($file)).StartsWith($Root)) {
            $ext = [IO.Path]::GetExtension($file)
            $context.Response.ContentType = if ($types.ContainsKey($ext)) { $types[$ext] } else { 'application/octet-stream' }
            $bytes = [IO.File]::ReadAllBytes($file)
            $context.Response.ContentLength64 = $bytes.Length
            $context.Response.OutputStream.Write($bytes, 0, $bytes.Length)
        } else {
            $context.Response.StatusCode = 404
        }
        $context.Response.Close()
    }
} finally {
    $listener.Stop()
}
