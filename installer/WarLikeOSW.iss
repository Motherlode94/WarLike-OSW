; Installateur de WarLike OSW (Inno Setup 6.3 ou plus récent).
; Construit par la CI : ISCC.exe /DAppVersion=x.y.z installer\WarLikeOSW.iss
; Attend l'application publiée en mode autonome dans ..\publish-installer
; Installation par utilisateur : aucun droit administrateur n'est demandé.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

[Setup]
AppId={{8C5B0B5E-6C0B-4A55-9E53-0A7C2F6D4E11}
AppName=WarLike OSW
AppVersion={#AppVersion}
AppPublisher=WarLike
AppPublisherURL=https://github.com/Motherlode94/WarLike-OSW
AppSupportURL=https://github.com/Motherlode94/WarLike-OSW/issues
DefaultDirName={autopf}\WarLike OSW
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=WarLikeOSW-Setup-{#AppVersion}-x64
SetupIconFile=..\Assets\osw.ico
UninstallDisplayIcon={app}\WarLikeOSW.exe
UninstallDisplayName=WarLike OSW
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish-installer\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\WarLike OSW"; Filename: "{app}\WarLikeOSW.exe"
Name: "{autodesktop}\WarLike OSW"; Filename: "{app}\WarLikeOSW.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\WarLikeOSW.exe"; Description: "{cm:LaunchProgram,WarLike OSW}"; Flags: nowait postinstall skipifsilent
