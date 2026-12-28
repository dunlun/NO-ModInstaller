Unicode true
Name "DML — DunluN's Mod Launcher"
BrandingText "DML   /   ${DISPLAY_VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductVersion" "${DISPLAY_VERSION}"
VIAddVersionKey "FileVersion" "${VERSION}.0"
VIAddVersionKey "FileDescription" "DML installer"
VIAddVersionKey "LegalCopyright" "DML contributors"
OutFile "DML-Setup.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\DML"
Icon "setup.ico"
SetCompressor /SOLID lzma
Var Existing
Function .onInit
    IfSilent done
    StrCmp $INSTDIR "$LOCALAPPDATA\Programs\DML" 0 done
    ReadRegStr $0 HKCU "Software\dunlun\DML" "InstallDir"
    StrCmp $0 "" legacy
    IfFileExists "$0\DML.exe" 0 legacy
    StrCpy $INSTDIR "$0"
    StrCpy $Existing "yes"
    Goto done
    legacy:
    IfFileExists "$LOCALAPPDATA\Programs\NO-ModInstaller-Qt\NO-ModInstaller-Qt.exe" 0 done
    StrCpy $INSTDIR "$LOCALAPPDATA\Programs\NO-ModInstaller-Qt"
    StrCpy $Existing "yes"
    done:
FunctionEnd
Function un.onInit
    System::Call 'kernel32::OpenMutexW(i 0x00100000, i 0, w "Local\dunlun.NO-ModInstaller") p .r0'
    StrCmp $0 0 done
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_OK|MB_ICONEXCLAMATION "DML is running. Please close it before uninstalling." /SD IDOK
    Abort
    done:
FunctionEnd
Function ChooseFolder
    StrCmp $Existing "yes" 0 +2
    Abort
FunctionEnd
Function CheckFolder
    IfFileExists "$INSTDIR\DML.exe" ok
    FindFirst $0 $1 "$INSTDIR\*.*"
    loop:
    StrCmp $1 "" empty
    StrCmp $1 "." next
    StrCmp $1 ".." next
    FindClose $0
    MessageBox MB_ICONEXCLAMATION "The folder you selected contains files. Please, choose another destination folder or empty selected folder manually."
    Abort
    next:
    FindNext $0 $1
    Goto loop
    empty:
    FindClose $0
    ok:
FunctionEnd
DirText "Choose where to install DunluN's Mod Launcher. Select a dedicated folder you can write to. You will select the game folder separately in DML."
Page directory ChooseFolder "" CheckFolder
Page instfiles
Section
    SetOutPath "$INSTDIR"
    File /r "${APP}\*"
    IfFileExists "$INSTDIR\NO-ModInstaller-Qt.exe" 0 +2
    File /oname=NO-ModInstaller-Qt.exe "${APP}\DML.exe"
    WriteUninstaller "$INSTDIR\Uninstall.exe"
    IfSilent done
    WriteRegStr HKCU "Software\dunlun\DML" "InstallDir" "$INSTDIR"
    Delete "$SMPROGRAMS\NO-ModInstaller Qt.lnk"
    CreateShortcut "$SMPROGRAMS\DML.lnk" "$INSTDIR\DML.exe"
    Exec '"$INSTDIR\DML.exe"'
    done:
SectionEnd
Section "Uninstall"
    ReadRegStr $0 HKCU "Software\dunlun\DML" "InstallDir"
    StrCmp $0 $INSTDIR 0 +3
    Delete "$SMPROGRAMS\DML.lnk"
    DeleteRegValue HKCU "Software\dunlun\DML" "InstallDir"
    Delete "$INSTDIR\NO-ModInstaller-Qt.exe"
    !include "remove.nsh"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
SectionEnd
