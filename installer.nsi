Unicode true

!include "MUI2.nsh"

!define APPNAME "ASYSmic"
!define APPVER "0.1.0"

!ifndef OUTFILE
  !define OUTFILE "dist/asysmic-${APPVER}-setup.exe"
!endif
!ifndef BUNDLE_FFMPEG
  !define BUNDLE_FFMPEG 0
!endif
!define PUBLISHER "ASYS科技"

Name "${APPNAME}"
OutFile "${OUTFILE}"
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
!define MUI_FINISHPAGE_RUN "$INSTDIR\asysmic.exe"
!define MUI_FINISHPAGE_RUN_TEXT "$(FINISH_RUN)"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "TradChinese"
!insertmacro MUI_LANGUAGE "English"

; ---- 多语言 ----
LangString SEC_MAIN        ${LANG_SIMPCHINESE} "主程序（必需）"
LangString SEC_MAIN        ${LANG_TRADCHINESE} "主程式（必須）"
LangString SEC_MAIN        ${LANG_ENGLISH}     "Main program (required)"
LangString SEC_DESKTOP     ${LANG_SIMPCHINESE} "桌面快捷方式"
LangString SEC_DESKTOP     ${LANG_TRADCHINESE} "桌面捷徑"
LangString SEC_DESKTOP     ${LANG_ENGLISH}     "Desktop shortcut"
LangString FINISH_RUN      ${LANG_SIMPCHINESE} "运行 ASYSmic"
LangString FINISH_RUN      ${LANG_TRADCHINESE} "執行 ASYSmic"
LangString FINISH_RUN      ${LANG_ENGLISH}     "Run ASYSmic"
LangString UNINSTALL_LINK  ${LANG_SIMPCHINESE} "卸载 ASYSmic.lnk"
LangString UNINSTALL_LINK  ${LANG_TRADCHINESE} "解除安裝 ASYSmic.lnk"
LangString UNINSTALL_LINK  ${LANG_ENGLISH}     "Uninstall ASYSmic.lnk"

Section "$(SEC_MAIN)" SEC_MAIN
  SectionIn RO
  SetOutPath "$INSTDIR"
  File "build\asysmic.exe"
  File "build\*.dll"
  !if ${BUNDLE_FFMPEG} == 1
    SetOutPath "$INSTDIR\ffmpeg"
    File "build\ffmpeg\*.*"
    SetOutPath "$INSTDIR"
  !endif
  WriteUninstaller "$INSTDIR\uninstall.exe"

  WriteRegStr HKCU "Software\asysmic" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "DisplayName" "ASYSmic"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "DisplayVersion" "${APPVER}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "Publisher" "${PUBLISHER}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "UninstallString" "$INSTDIR\uninstall.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "DisplayIcon" "$INSTDIR\asysmic.exe"
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic" "NoRepair" 1

  CreateDirectory "$SMPROGRAMS\ASYSmic"
  CreateShortCut "$SMPROGRAMS\ASYSmic\ASYSmic.lnk" "$INSTDIR\asysmic.exe"
  CreateShortCut "$SMPROGRAMS\ASYSmic\Uninstall ASYSmic.lnk" "$INSTDIR\uninstall.exe"
SectionEnd

Section "$(SEC_DESKTOP)" SEC_DESKTOP
  CreateShortCut "$DESKTOP\ASYSmic.lnk" "$INSTDIR\asysmic.exe"
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  Delete "$DESKTOP\ASYSmic.lnk"
  Delete "$SMPROGRAMS\ASYSmic\ASYSmic.lnk"
  Delete "$SMPROGRAMS\ASYSmic\Uninstall ASYSmic.lnk"
  RMDir "$SMPROGRAMS\ASYSmic"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\asysmic"
  DeleteRegKey HKCU "Software\asysmic"
SectionEnd
