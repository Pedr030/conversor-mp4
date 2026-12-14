# Conversor de video -> MP4 (usa ffmpeg)
# Uso: arraste arquivos ou pastas sobre "Converter para MP4.bat"
param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Caminhos)

$ErrorActionPreference = 'Stop'
$extensoes = @('.mov', '.mkv', '.avi', '.wmv', '.flv', '.webm', '.m4v', '.3gp', '.mts', '.m2ts', '.mpg', '.mpeg')

function Find-Tool($nome) {
    $cmd = Get-Command $nome -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $base = Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages'
    if (Test-Path $base) {
        $achado = Get-ChildItem $base -Recurse -Filter "$nome.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($achado) { return $achado.FullName }
    }
    return $null
}

$ffmpeg = Find-Tool 'ffmpeg'
$ffprobe = Find-Tool 'ffprobe'
if (-not $ffmpeg) {
    Write-Host "ffmpeg nao encontrado. Instale com:  winget install Gyan.FFmpeg" -ForegroundColor Red
    exit 1
}

if (-not $Caminhos -or $Caminhos.Count -eq 0) {
    Write-Host "Arraste um ou mais videos (ou uma pasta) sobre o arquivo 'Converter para MP4.bat'." -ForegroundColor Yellow
    exit 0
}

# Junta os arquivos (pastas sao varridas, incluindo subpastas)
$arquivos = foreach ($c in $Caminhos) {
    if (Test-Path -LiteralPath $c -PathType Container) {
        Get-ChildItem -LiteralPath $c -Recurse -File | Where-Object { $extensoes -contains $_.Extension.ToLower() }
    } elseif (Test-Path -LiteralPath $c) {
        Get-Item -LiteralPath $c
    }
}

$ok = 0; $falhas = 0; $i = 0
foreach ($f in $arquivos) {
    $i++
    $saida = Join-Path $f.DirectoryName ($f.BaseName + '.mp4')
    if ($f.Extension.ToLower() -eq '.mp4') { Write-Host "[$i] Ja e MP4, pulando: $($f.Name)"; continue }
    $n = 1
    while (Test-Path -LiteralPath $saida) { $saida = Join-Path $f.DirectoryName ("$($f.BaseName) ($n).mp4"); $n++ }

    # Descobre os codecs para decidir: copia direta (instantaneo, sem perda) ou recodificar
    $vcodec = ''; $acodec = ''
    if ($ffprobe) {
        $vcodec = (& $ffprobe -v error -select_streams v:0 -show_entries stream=codec_name -of csv=p=0 "$($f.FullName)" 2>$null | Select-Object -First 1)
        $acodec = (& $ffprobe -v error -select_streams a:0 -show_entries stream=codec_name -of csv=p=0 "$($f.FullName)" 2>$null | Select-Object -First 1)
    }
    $podeCopiar = ($vcodec -eq 'h264') -and ($acodec -in @('aac', '', $null))

    Write-Host ""
    if ($podeCopiar) {
        Write-Host "[$i/$($arquivos.Count)] $($f.Name)  ->  copia rapida (sem perda)" -ForegroundColor Cyan
        $args_ = @('-hide_banner', '-loglevel', 'error', '-stats', '-i', $f.FullName,
                   '-map', '0:v:0', '-map', '0:a?', '-c', 'copy', '-movflags', '+faststart', $saida)
    } else {
        Write-Host "[$i/$($arquivos.Count)] $($f.Name)  ->  recodificando para H.264/AAC (video: $vcodec)" -ForegroundColor Cyan
        $args_ = @('-hide_banner', '-loglevel', 'error', '-stats', '-i', $f.FullName,
                   '-map', '0:v:0', '-map', '0:a?',
                   '-c:v', 'libx264', '-preset', 'medium', '-crf', '20', '-pix_fmt', 'yuv420p',
                   '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', $saida)
    }

    & $ffmpeg @args_
    if ($LASTEXITCODE -eq 0 -and (Test-Path -LiteralPath $saida)) {
        $mb = [math]::Round((Get-Item -LiteralPath $saida).Length / 1MB, 1)
        Write-Host "    OK: $saida ($mb MB)" -ForegroundColor Green
        $ok++
    } else {
        Write-Host "    FALHOU: $($f.Name)" -ForegroundColor Red
        if (Test-Path -LiteralPath $saida) { Remove-Item -LiteralPath $saida }
        $falhas++
    }
}

Write-Host ""
Write-Host "Concluido: $ok convertido(s), $falhas falha(s). O original foi mantido." -ForegroundColor Yellow
