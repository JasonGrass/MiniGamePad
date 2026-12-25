#ifndef PublishDir
  #error PublishDir must point at the framework-dependent publish folder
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
DisableWelcomePage=no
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

[Messages]
chinesesimplified.WelcomeLabel2=即将安装 [name/ver]。运行 GamePad 需要另行安装 .NET 10 桌面运行时 (x64)。%n%n升级前请退出 GamePad。升级将清理原安装根目录和运行时语言目录中的 EXE 和 DLL。请将模拟器等其他程序放在单独的目录中。
english.WelcomeLabel2=GamePad requires the .NET 10 Desktop Runtime (x64), installed separately.%n%nClose GamePad before upgrading. Setup removes EXE and DLL files in the previous installation root and runtime language folders. Keep other programs in separate folders.

[CustomMessages]
chinesesimplified.CleanupFailed=无法清理旧版本文件。请退出 GamePad，关闭占用该文件的程序后重试。%n%1
english.CleanupFailed=Cannot remove an old GamePad file. Close GamePad and any application using this file, then retry.%n%1

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\GamePad"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\GamePad"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,GamePad}"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  BackupSuffix = '.gamepad-previous';
  ReparsePoint = $400;

var
  Staged: TStringList;

function FileAttributes(Path: String): Cardinal;
  external 'GetFileAttributesW@kernel32.dll stdcall';

// Rename on the same volume before copying. Roll back on cancellation or a locked file.
procedure FinishCleanup(Installed: Boolean);
var
  I: Integer;
  Original, Backup: String;
begin
  if Staged = nil then Exit;
  for I := Staged.Count - 1 downto 0 do begin
    Original := Staged[I];
    Backup := Original + BackupSuffix;
    if Installed then begin
      if not DeleteFile(Backup) then Log('Cannot remove old binary: ' + Backup);
    end else if not RenameFile(Backup, Original) then
      Log('Cannot restore old binary, retained at: ' + Backup);
  end;
  Staged.Clear;
end;

function StageBinaries(const Dir: String): String;
var
  Entry: TFindRec;
  Path, Ext: String;
begin
  Result := '';
  if not DirExists(Dir) then Exit;
  if (FileAttributes(Dir) and ReparsePoint) <> 0 then Exit;
  if not FindFirst(AddBackslash(Dir) + '*', Entry) then Exit;
  try
    repeat
      if (Entry.Attributes and (FILE_ATTRIBUTE_DIRECTORY or ReparsePoint)) = 0 then begin
        Path := AddBackslash(Dir) + Entry.Name;
        Ext := Lowercase(ExtractFileExt(Entry.Name));
        // Inno manages its own uninstaller. The installer may itself be in {app}.
        if ((Ext = '.dll') or ((Ext = '.exe') and
            (Pos('unins', Lowercase(Entry.Name)) <> 1))) and
            (CompareText(Path, ExpandConstant('{srcexe}')) <> 0) then begin
          if FileExists(Path + BackupSuffix) or not RenameFile(Path, Path + BackupSuffix) then begin
            Result := FmtMessage(CustomMessage('CleanupFailed'), [Path]);
            Exit;
          end;
          Staged.Add(Path);
        end;
      end;
    until not FindNext(Entry);
  finally
    FindClose(Entry);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Root: String;
  Languages: TArrayOfString;
  I: Integer;
begin
  Result := '';
  Root := ExpandConstant('{app}');
  // Never clean an arbitrary destination chosen on the directory page.
  if not (FileExists(Root + '\GamePad.App.runtimeconfig.json') and
          FileExists(Root + '\GamePad.App.deps.json') and
          (FileExists(Root + '\GamePad.App.exe') or FileExists(Root + '\GamePad.App.dll'))) then Exit;
  if (FileAttributes(Root) and ReparsePoint) <> 0 then Exit;

  if Staged = nil then Staged := TStringList.Create;
  Result := StageBinaries(Root);
  // Only the former .NET satellite folders belong to the app, not ROM or emulator folders.
  Languages := ['cs', 'de', 'es', 'fr', 'it', 'ja', 'ko', 'pl', 'pt-BR', 'ru', 'tr', 'zh-Hans', 'zh-Hant'];
  for I := 0 to GetArrayLength(Languages) - 1 do
    if Result = '' then Result := StageBinaries(Root + '\' + Languages[I]);
  Log(Format('Staged %d old GamePad binaries', [Staged.Count]));
  if Result <> '' then FinishCleanup(False);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then FinishCleanup(True);
end;

procedure DeinitializeSetup;
begin
  FinishCleanup(False);
  if Staged <> nil then Staged.Free;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
begin
  if CurUninstallStep <> usUninstall then Exit;
  if RegQueryStringValue(HKCU, RunKey, 'GamePad.App', Command) and
     (CompareText(Command, ExpandConstant('"{app}\{#AppExe}"')) = 0) then
    RegDeleteValue(HKCU, RunKey, 'GamePad.App');
end;
