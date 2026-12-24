Unicode true
Name "NO-ModInstaller Qt Preview"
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
    CreateShortcut "$SMPROGRAMS\NO-ModInstaller Qt.lnk" "$INSTDIR\NO-ModInstaller-Qt.exe"
    IfSilent done
    Exec '"$INSTDIR\NO-ModInstaller-Qt.exe"'
    done:
SectionEnd
Section "Uninstall"
    Delete "$SMPROGRAMS\NO-ModInstaller Qt.lnk"
    !include "remove.nsh"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
SectionEnd
