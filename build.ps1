# Gera o icone e compila o ConversorMP4.exe usando o compilador C# que vem com o Windows
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }

& powershell -NoProfile -ExecutionPolicy Bypass -File "$root\src\make-icon.ps1" -Out "$root\src\app.ico"
& $csc /nologo /target:winexe /optimize+ "/win32icon:$root\src\app.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$root\ConversorMP4.exe" "$root\src\ConversorMP4.cs" "$root\src\DownloadTab.cs" "$root\src\TrimDialog.cs" "$root\src\Updater.cs"
if ($LASTEXITCODE -eq 0) { Write-Host "OK: $root\ConversorMP4.exe" -ForegroundColor Green } else { exit $LASTEXITCODE }

