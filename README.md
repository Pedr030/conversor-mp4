# Conversor de Vídeo e Áudio

Programa para Windows que converte vídeos e áudios para o formato que você escolher. A janela é escura e você só arrasta os arquivos.

## Formatos de saída

Escolha no menu **Converter para**:

| Vídeo | Áudio |
|---|---|
| **MP4**: compatível com tudo (celular, TV, WhatsApp) | **MP3**: compatível com tudo |
| **MKV**: aceita de tudo, ótimo para filmes | **M4A**: AAC, mais nítido que o MP3 no mesmo tamanho |
| **MOV**: padrão da Apple | **OGG**: Vorbis, aberto e leve |
| **WEBM**: para a web, arquivo menor (mais lento) | **FLAC**: sem perda de qualidade, comprimido |
| | **WAV**: sem compressão |

Qualquer arquivo de entrada vale para qualquer saída. Dá para extrair o áudio de um vídeo (MP4 → MP3), converter WAV em MP3, MOV em MP4 e assim por diante.

## Recursos

- **Arrastar e soltar** arquivos ou pastas inteiras, ou clicar para escolher.
- **Conversão sem perda quando possível.** Se o vídeo já tem o codec certo (ex.: MOV com H.264), ele só troca o "envelope" em segundos.
- **Limite de tamanho em MB**, para vídeo e para os áudios com perda (MP3, M4A, OGG). O programa calcula o bitrate ideal para caber no tamanho escolhido.
  - No vídeo, se o limite for apertado, reduz a resolução (ex.: 1080p → 720p) para manter a imagem nítida. No fim, confere o tamanho e refaz com ajuste fino se passou.
  - No áudio, a qualidade escolhida (128 a 320 kbps) funciona como máximo: o programa só reduz se precisar para caber.
  - Se o limite for impossível para a duração do arquivo, avisa qual é o mínimo em MB.
- **Aceleração por GPU** para MP4, MKV e MOV. Detecta NVIDIA (NVENC), Intel (Quick Sync) ou AMD (AMF) e usa a CPU automaticamente se a GPU falhar.
- **Vídeos HDR de iPhone** têm as cores convertidas corretamente para SDR.
- **Cortar trecho:** converta só uma parte do vídeo ou áudio. Digite início e fim (1:30, 0:01:30 ou segundos) ou clique em **Linha do tempo…** para ver o quadro e arrastar as alças.
- **GIF animado** (formato GIF): 3 qualidades, respeita o limite de MB e combina com o corte de trecho.
- **Fila em paralelo:** converta 1, 2 ou 3 arquivos ao mesmo tempo.
- **Aba "Baixar da internet":** cole o link (YouTube e outros sites) e baixe em MP4 (até 1080p) ou MP3. Usa o [yt-dlp](https://github.com/yt-dlp/yt-dlp), que precisa estar instalado (`winget install yt-dlp.yt-dlp`) ou ao lado do .exe. Baixe só o que você tem permissão para baixar.
- **O original nunca é apagado nem sobrescrito.**
- **As configurações ficam salvas** (formato, limite, qualidade, pasta de destino).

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

## Dica: converter direto

Arraste os arquivos sobre o `ConversorMP4.exe`, ou rode pelo terminal com `--iniciar` para abrir e já converter com as configurações salvas:

```powershell
.\ConversorMP4.exe "meu video.mov" --iniciar
```

## Compilar

Não precisa instalar nada. O compilador C# já vem com o Windows:

```powershell
.\build.ps1
```

Gera o `ConversorMP4.exe` na raiz do projeto.

## Estrutura

- `src/ConversorMP4.cs`: janela principal e conversão (WinForms).
- `src/DownloadTab.cs`: aba de download (yt-dlp).
- `src/TrimDialog.cs`: janela da linha do tempo para cortar.
- `src/make-icon.ps1`: gera o ícone `app.ico`.
- `build.ps1`: gera o ícone e compila.
- `ConverterVideo.ps1` + `Converter para MP4.bat`: versão simples por script, sem janela (só MP4).
