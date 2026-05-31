param([string]$Version = "1.0.0")

$root     = $PSScriptRoot
$proj     = "$root\HRC\HRC.csproj"
$distApp  = "$root\dist\app"
$distInst = "$root\dist\installer"
$iss      = "$root\installer\HRC.iss"
$iscc     = "C:\Users\bnich\AppData\Local\Programs\Inno Setup 6\ISCC.exe"

Write-Host "Building HRC v$Version..." -ForegroundColor Cyan

# Clean dist
Remove-Item $distApp  -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item $distInst -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $distApp  | Out-Null
New-Item -ItemType Directory -Force $distInst | Out-Null

# Publish
dotnet publish $proj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:Version=$Version `
    -p:FileVersion=$Version `
    -o $distApp

if ($LASTEXITCODE -ne 0) { Write-Host "Publish failed." -ForegroundColor Red; exit 1 }

# Compile installer
& $iscc $iss "/DAppVersion=$Version" 2>&1 | Where-Object { $_ -notmatch "^$" }

if ($LASTEXITCODE -ne 0) { Write-Host "Installer compile failed." -ForegroundColor Red; exit 1 }

$installer = Get-Item "$distInst\HRC_Setup_$Version.exe"
Write-Host ""
Write-Host "Done! Installer: $($installer.FullName)" -ForegroundColor Green
Write-Host "Size: $([math]::Round($installer.Length/1MB,1)) MB"
