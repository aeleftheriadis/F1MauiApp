$ErrorActionPreference = 'Stop'
$version = 'v1.4.0'
$windows = $env:OS -eq 'Windows_NT'
if ($windows) {
    $asset = "age-$version-windows-amd64.zip"
    $sha256 = '127128b0b996b289f83515cf623665c720260cbfbb3546fbf5954e5f50b7b45f'
    $exe = 'age.exe'
} else {
    $asset = "age-$version-linux-amd64.tar.gz"
    $sha256 = '63d2f666efd5456eff86c956449ecb322f2b6eb6c5a5af4714ebb318650867cd'
    $exe = 'age'
}
$directory = Join-Path $env:RUNNER_TEMP 'f1app-age'
$archive = Join-Path $directory $asset
New-Item -ItemType Directory -Path $directory | Out-Null
Invoke-WebRequest -UseBasicParsing -Uri "https://github.com/FiloSottile/age/releases/download/$version/$asset" `
    -TimeoutSec 60 -OutFile $archive
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $sha256) {
    throw 'age release archive checksum mismatch.'
}
if ($windows) {
    Expand-Archive -LiteralPath $archive -DestinationPath $directory
} else {
    tar -xzf $archive -C $directory
    if ($LASTEXITCODE -ne 0) { throw 'Could not extract the verified age archive.' }
}
$bin = Join-Path $directory 'age'
& (Join-Path $bin $exe) --version
if ($LASTEXITCODE -ne 0) { throw 'Could not run the verified age binary.' }
Add-Content -LiteralPath $env:GITHUB_PATH -Value $bin -Encoding utf8
