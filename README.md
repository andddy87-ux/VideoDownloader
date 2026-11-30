# VideoDownloader

Desktop-приложение для Windows 10/11 (x64) для законной загрузки видео с веб-сайтов.  
Основано на **yt-dlp** и **FFmpeg**, написано на **C# / .NET 8 / WPF**.

> **Правовая оговорка.** Используйте только для загрузки контента, на который у вас есть права:
> собственные материалы, контент под свободными лицензиями или с разрешения правообладателя.
> Приложение не обходит DRM-защиту.

---

## Возможности

| | |
|---|---|
| Анализ URL | Метаданные, превью, все доступные форматы до начала загрузки |
| Выбор качества | Таблица форматов + пресеты (Лучшее / 1080p / 720p / Только аудио) |
| Плейлисты | Список с чекбоксами для выборочной загрузки |
| Форматы | MP4, MKV, WEBM, MP3, M4A, OPUS, FLAC |
| Менеджер загрузок | Параллельная очередь, пауза / возобновление / повтор |
| Прогресс | % · скорость · ETA · размер в реальном времени |
| Ремукс | `-c copy` по умолчанию — без перекодирования |
| Докачка | `--continue` при прерывании |
| Темы | Светлая / тёмная |
| Обновление | Авто-обновление yt-dlp из настроек |

---

## Быстрый старт

### Требования

- Windows 10 / 11 (x64)
- .NET 8 SDK — [скачать](https://dotnet.microsoft.com/download/dotnet/8)
- PowerShell 7+ (для скрипта загрузки зависимостей)

### 1. Клонировать репозиторий

```powershell
git clone https://github.com/YOUR_USERNAME/VideoDownloader.git
cd VideoDownloader
```

### 2. Загрузить бинарники (yt-dlp + FFmpeg)

```powershell
.\scripts\download-deps.ps1
```

Скрипт скачивает последние версии в папку `VideoDownloader/bin/`.

### 3. Собрать и запустить

```powershell
dotnet run --project VideoDownloader/VideoDownloader.csproj
```

### 4. Portable-сборка (один .exe)

```powershell
dotnet publish VideoDownloader/VideoDownloader.csproj `
    -c Release -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -o ./publish
```

Скопируйте папку `VideoDownloader/bin/` рядом с `VideoDownloader.exe` в `publish/bin/`.

### 5. Инсталлятор (Inno Setup 6)

```powershell
# После сборки в ./publish
iscc build\installer.iss
# Результат: build\Output\VideoDownloader-Setup-1.0.0-x64.exe
```

---

## Структура проекта

```
VideoDownloader/
├── .github/workflows/
│   ├── build.yml       # CI: сборка на каждый push/PR
│   └── release.yml     # CD: portable ZIP + инсталлятор при теге v*.*.*
├── VideoDownloader/
│   ├── Core/           # ProcessRunner, YtDlpWrapper, YtDlpException
│   ├── Helpers/        # ArgumentSanitizer, FileSizeHelper, ProgressParser
│   ├── Models/         # AppSettings, DownloadTask, MediaFormat, VideoInfo
│   ├── Services/       # DI-сервисы (Queue, YtDlp, Settings, BinaryUpdater)
│   ├── ViewModels/     # MVVM (CommunityToolkit.Mvvm)
│   ├── Converters/     # WPF value converters
│   ├── Resources/      # Light.xaml, Dark.xaml, Styles.xaml
│   ├── Views/          # MainWindow, SettingsWindow, PlaylistWindow, DisclaimerWindow
│   └── bin/            # yt-dlp.exe, ffmpeg.exe, ffprobe.exe (не в git)
├── build/
│   └── installer.iss   # Inno Setup 6
├── scripts/
│   └── download-deps.ps1
└── VideoDownloader.sln
```

---

## CI / CD

| Событие | Workflow | Артефакты |
|---|---|---|
| Push в `main` / PR | `build.yml` | — (только проверка компиляции) |
| Push тега `v1.2.3` | `release.yml` | Portable ZIP + Setup.exe → GitHub Release |

### Создание релиза

```powershell
git tag v1.0.0
git push origin v1.0.0
```

GitHub Actions автоматически соберёт оба артефакта и создаст черновик релиза.

---

## Настройки

| Параметр | Описание |
|---|---|
| Папка сохранения | Куда сохраняются файлы |
| Шаблон имени | yt-dlp шаблон (%(title)s, %(id)s, …) |
| Одновременных загрузок | 1–10 |
| Потоков на фрагмент | 1–16 (для HLS/DASH) |
| Лимит скорости | KB/s, 0 = без ограничений |
| Прокси | http:// или socks5:// |
| Cookies | Netscape-формат (экспорт из браузера) |
| Ремукс | Контейнер без перекодирования (по умолчанию) |

---

## Зависимости

| Пакет | Назначение |
|---|---|
| `CommunityToolkit.Mvvm` | MVVM: RelayCommand, ObservableProperty |
| `Microsoft.Extensions.DependencyInjection` | DI-контейнер |
| `Serilog` + `Serilog.Sinks.File` | Файловое логирование |
| `yt-dlp` (bundled) | Загрузка медиа |
| `ffmpeg` (bundled) | Мультиплексирование / конвертация |

---

## Лицензия

MIT — см. [LICENSE](LICENSE).  
yt-dlp распространяется под лицензией [Unlicense](https://github.com/yt-dlp/yt-dlp/blob/master/LICENSE).  
FFmpeg распространяется под лицензией [GPL v2+](https://ffmpeg.org/legal.html).
