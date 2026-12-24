Unicode true
Name "NO-ModInstaller Qt 2.0"
OutFile "NO-ModInstaller-Qt-Setup.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\NO-ModInstaller-Qt"
Icon "launcher.ico"
SetCompressor /SOLID lzma
Page instfiles
Section
    SetOutPath "$INSTDIR"
    File /r "${APP}\*"
    WriteUninstaller "$INSTDIR\Uninstall.exe"
    IfSilent done
    CreateShortcut "$SMPROGRAMS\NO-ModInstaller Qt.lnk" "$INSTDIR\NO-ModInstaller-Qt.exe"
    Exec '"$INSTDIR\NO-ModInstaller-Qt.exe"'
    done:
SectionEnd
Section "Uninstall"
    Delete "$SMPROGRAMS\NO-ModInstaller Qt.lnk"
    !include "remove.nsh"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
SectionEnd
