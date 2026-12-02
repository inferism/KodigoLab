$ErrorActionPreference = "Stop"

$RootDir = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$TmpPub = Join-Path $RootDir ".tmp-vbnet-pub"
$TargetDir = Join-Path $RootDir "hub\public\labs\vbnet-winforms"
$Csproj = Join-Path $RootDir "labs\vbnet-winforms\KodigoLab.VbLab\KodigoLab.VbLab.csproj"

if (Test-Path $TmpPub) { Remove-Item -Recurse -Force $TmpPub }
if (Test-Path $TargetDir) { Remove-Item -Recurse -Force $TargetDir }
New-Item -ItemType Directory -Force -Path $TargetDir | Out-Null

dotnet publish $Csproj -c Release -o $TmpPub
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Copy-Item -Path (Join-Path $TmpPub "wwwroot\*") -Destination $TargetDir -Recurse -Force
Remove-Item -Recurse -Force $TmpPub

$IndexHtml = Join-Path $TargetDir "index.html"
$Content = [System.IO.File]::ReadAllText($IndexHtml)
$Content = $Content.Replace('<base href="/" />', '<base href="/labs/vbnet-winforms/" />')
[System.IO.File]::WriteAllText($IndexHtml, $Content, (New-Object System.Text.UTF8Encoding $false))

Remove-Item -Force (Join-Path $TargetDir "index.html.br"), (Join-Path $TargetDir "index.html.gz") -ErrorAction SilentlyContinue

npm --prefix (Join-Path $RootDir "hub") ci
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

npm --prefix (Join-Path $RootDir "hub") run build
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
