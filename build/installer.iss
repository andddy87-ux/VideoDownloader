; Inno Setup 6 script
; Build: iscc build\installer.iss
; Requires: dotnet publish first (see .github/workflows/release.yml)

#define AppName      "VideoDownloader"
#define AppVersion   "1.0.0"
#define AppPublisher "VideoDownloader Contributors"
#define AppURL       "https://github.com/YOUR_USERNAME/VideoDownloader"
#define AppExe       "VideoDownloader.exe"
#define SourceDir    "..\publish"

[Setup]
AppId={{B7C4A2D1-9E3F-4A5B-8C2D-1F0E9D8C7B6A}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}/issues
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
OutputBaseFilename={#AppName}-Setup-{#AppVersion}-x64
OutputDir=Output
Compression=lzma2/ultra64
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64
ArchitecturesAllowed=x64
MinVersion=10.0.17763
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExe}
VersionInfoVersion={#AppVersion}
VersionInfoCompany={#AppPublisher}
VersionInfoDescription={#AppName} Installer

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Main executable (single-file publish)
Source: "{#SourceDir}\{#AppExe}";   DestDir: "{app}"; Flags: ignoreversion

; Bundled binaries
Source: "{#SourceDir}\bin\yt-dlp.exe";   DestDir: "{app}\bin"; Flags: ignoreversion
Source: "{#SourceDir}\bin\ffmpeg.exe";   DestDir: "{app}\bin"; Flags: ignoreversion
Source: "{#SourceDir}\bin\ffprobe.exe";  DestDir: "{app}\bin"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}";       Filename: "{app}\{#AppExe}"
Name: "{group}\Удалить {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}";
    Description: "Запустить {#AppName}";
    Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\VideoDownloader\logs"
