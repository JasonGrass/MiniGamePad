#ifndef PublishDir
  #error PublishDir must point at the self-contained publish folder
#endif
#define AppExe "GamePad.App.exe"
#define AppVer GetVersionNumbersString(PublishDir + "\" + AppExe)

[Setup]
AppId={{0A744609-6CE5-4572-86BF-7BC1AA283E7D}
AppName=GamePad
AppVersion={#AppVer}
AppPublisher=Jgrass
DefaultDirName={localappdata}\Programs\GamePad
DefaultGroupName=GamePad
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
DisableProgramGroupPage=yes
WizardStyle=modern
SetupIconFile=..\src\GamePad.App\Assets\GamePad.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\artifacts\installer
OutputBaseFilename=GamePad-{#AppVer}-win-x64-Setup
Compression=lzma2
SolidCompression=yes
ChangesAssociations=no

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\GamePad"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\GamePad"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,GamePad}"; Flags: nowait postinstall skipifsilent
