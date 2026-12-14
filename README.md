# Conversor MP4

Programa para Windows que converte vídeos (MOV, MKV, AVI, WEBM, WMV…) para MP4. A janela é escura e você só arrasta os arquivos.

## Recursos

- **Arrastar e soltar** vídeos ou pastas inteiras, ou clicar para escolher.
- **Conversão sem perda quando possível.** Se o vídeo já é H.264, ele só muda de "envelope" (MOV → MP4) em segundos.
- **Limite de tamanho em MB.** O programa calcula o bitrate ideal para caber no tamanho escolhido. Quando o limite é apertado, reduz a resolução (ex.: 1080p → 720p) para manter a imagem nítida. No fim, confere o tamanho e refaz com ajuste fino se passou.
- **Aceleração por GPU.** Detecta NVIDIA (NVENC), Intel (Quick Sync) ou AMD (AMF) e usa a CPU automaticamente se a GPU falhar.
- **Vídeos HDR de iPhone** têm as cores convertidas corretamente para SDR.
- **O original nunca é apagado nem sobrescrito.**
- **As configurações ficam salvas** (limite, GPU, pasta de destino).

## Requisitos

- Windows 10 ou 11 (usa o .NET Framework 4, que já vem no Windows).
- [ffmpeg](https://ffmpeg.org/). Instale com:
  ```powershell
  winget install Gyan.FFmpeg
  ```
  Outra opção: coloque `ffmpeg.exe` e `ffprobe.exe` na mesma pasta do `ConversorMP4.exe`. Se o ffmpeg não for encontrado, o programa oferece instalar.

> Para usar a GPU NVIDIA, o ffmpeg 9.x exige o driver 610 ou mais novo. Em placas da série GTX 10 (driver 58x), use o ffmpeg 8.0: `winget install Gyan.FFmpeg -v 8.0`.

## Download

Baixe o `ConversorMP4.exe` em **Releases**.

## Compilar

Não precisa instalar nada. O compilador C# já vem com o Windows:

```powershell
.\build.ps1
```

Gera o `ConversorMP4.exe` na raiz do projeto.

## Estrutura

- `src/ConversorMP4.cs`: o programa inteiro (WinForms).
- `src/make-icon.ps1`: gera o ícone `app.ico`.
- `build.ps1`: gera o ícone e compila.
- `ConverterVideo.ps1` + `Converter para MP4.bat`: versão simples por script, sem janela.
