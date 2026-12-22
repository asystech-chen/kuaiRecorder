Unicode true

!include "MUI2.nsh"

!define APPNAME "ASYSmic"
!define APPVER "0.1.0"
!define PUBLISHER "ASYS科技"

Name "${APPNAME}"
OutFile "dist/asysmic-${APPVER}-setup.exe"
InstallDir "$LOCALAPPDATA\Programs\asysmic"
InstallDirRegKey HKCU "Software\asysmic" "InstallDir"
RequestExecutionLevel user
BrandingText "ASYSmic ${APPVER}"

!define MUI_ICON "assets\app.ico"
!define MUI_UNICON "assets\app.ico"
!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\AsysMic.exe"
!define MUI_FINISHPAGE_RUN_TEXT "运行 ASYSmic"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "English"

Section "主程序（必需）" SEC_MAIN
  SectionIn RO
  SetOutPath "$INSTDIR"
  File "build\AsysMic.exe"
  File "build\*.dll"
  WriteUninstaller "$INSTDIR\uninstall.exe"

  WriteRegStr HKCU "Software\asysmic" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "DisplayName" "ASYSmic"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "DisplayVersion" "${APPVER}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "Publisher" "${PUBLISHER}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "UninstallString" "$INSTDIR\uninstall.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "DisplayIcon" "$INSTDIR\AsysMic.exe"
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "NoRepair" 1

  CreateDirectory "$SMPROGRAMS\ASYSmic"
  CreateShortCut "$SMPROGRAMS\ASYSmic\ASYSmic.lnk" "$INSTDIR\AsysMic.exe"
  CreateShortCut "$SMPROGRAMS\ASYSmic\卸载 ASYSmic.lnk" "$INSTDIR\uninstall.exe"
SectionEnd

Section "桌面快捷方式" SEC_DESKTOP
  CreateShortCut "$DESKTOP\ASYSmic.lnk" "$INSTDIR\AsysMic.exe"
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  Delete "$DESKTOP\ASYSmic.lnk"
  Delete "$SMPROGRAMS\ASYSmic\ASYSmic.lnk"
  Delete "$SMPROGRAMS\ASYSmic\卸载 ASYSmic.lnk"
  RMDir "$SMPROGRAMS\ASYSmic"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic"
  DeleteRegKey HKCU "Software\asysmic"
SectionEnd
