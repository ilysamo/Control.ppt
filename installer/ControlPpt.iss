; Instalador do Control.ppt (Inno Setup 6).
; Gerado pelo build.ps1 quando o Inno Setup está instalado:  ISCC.exe /DAppVersion=1.3.0 installer\ControlPpt.iss
; Faz o mesmo que a instalação embutida no exe (botão "Instalar e liberar para o celular"):
; copia para Arquivos de Programas, libera a porta no Windows (urlacl) e no Firewall e cria os atalhos.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#define AppName "Control.ppt"
#define AppExe "ControlPpt.exe"
#define Port "8765"
#define FwRule "Control.ppt"
#define RepoUrl "https://github.com/ilysamo/Control.ppt"

[Setup]
AppId=ControlPpt
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Anderson Oliveira
AppPublisherURL={#RepoUrl}
AppSupportURL={#RepoUrl}/issues
AppUpdatesURL={#RepoUrl}/releases/latest
VersionInfoVersion={#AppVersion}
VersionInfoDescription=Instalador do {#AppName}
; Mesma pasta da instalação embutida no exe (o programa procura o instalado aqui).
DefaultDirName={autopf}\Control.ppt
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=ControlPpt-{#AppVersion}-Setup
SetupIconFile=..\src\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
; O programa é encerrado pelo [Code] abaixo (ele fica na bandeja e não fecharia pelo "X").
CloseApplications=no
MinVersion=10.0

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Files]
Source: "..\dist\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LEIA-ME.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE.pt-BR.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{commondesktop}\Control.ppt - Slides pelo celular"; Filename: "{app}\{#AppExe}"; Comment: "Controle dos slides do PowerPoint pelo celular"
Name: "{commonprograms}\Control.ppt - Slides pelo celular"; Filename: "{app}\{#AppExe}"; Comment: "Controle dos slides do PowerPoint pelo celular"

[Run]
; Libera a porta para o celular (D:(A;;GX;;;WD) = "Todos" pela SID, funciona em Windows de qualquer idioma).
Filename: "{sys}\netsh.exe"; Parameters: "http delete urlacl url=http://+:{#Port}/"; Flags: runhidden
Filename: "{sys}\netsh.exe"; Parameters: "http add urlacl url=http://+:{#Port}/ sddl=D:(A;;GX;;;WD)"; Flags: runhidden; StatusMsg: "Liberando a porta {#Port} para o celular..."
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#FwRule}"""; Flags: runhidden
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#FwRule}"" dir=in action=allow protocol=TCP localport={#Port} profile=any description=""Control.ppt - controle de slides pelo celular"""; Flags: runhidden; StatusMsg: "Liberando o Firewall do Windows..."
Filename: "{app}\{#AppExe}"; Description: "Abrir o Control.ppt agora"; Flags: nowait postinstall skipifsilent runasoriginaluser

[UninstallRun]
Filename: "{sys}\netsh.exe"; Parameters: "http delete urlacl url=http://+:{#Port}/"; Flags: runhidden; RunOnceId: "DelUrlAcl"
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#FwRule}"""; Flags: runhidden; RunOnceId: "DelFwRule"

[Code]
const
  OldUninstKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\ControlPpt';

procedure CloseControlPpt;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM {#AppExe}', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Sleep(300);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseControlPpt;
  Result := '';
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  // Instalação antiga feita pelo próprio exe: remove a entrada dela em "Aplicativos",
  // para não aparecer duas vezes (esta instalação passa a ser a única).
  if CurStep = ssPostInstall then
    RegDeleteKeyIncludingSubkeys(HKLM, OldUninstKey);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    CloseControlPpt;
    // "Iniciar na Inicialização" grava este valor; sem o programa ele não serve mais.
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ControlPpt');
  end;
  if CurUninstallStep = usPostUninstall then
    DelTree(ExpandConstant('{localappdata}\ControlPpt'), True, True, True);
end;
