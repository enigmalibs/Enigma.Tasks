@echo off
rem Builds the release APK of Enigma tasks, artifacts\Enigma.Tasks-X.Y.Z.apk, signed with the release
rem key, from a cmd prompt: it runs android-signed-apk.ps1, beside this script, with no PowerShell
rem execution policy in the way.
rem
rem android-signed-apk.ps1 cleans the repository (git clean -dxf: every file git does not track is
rem deleted, keystores and artifacts\ kept; an untracked file that is not ignored stops it unless -Force
rem is given, and this script passes its arguments on), asks for the keystore password unless
rem ENIGMA_TASKS_KEY_PASS is set, and publishes the APK.
rem
rem android-signed-apk.bat -DebugKey signs with the SDK's debug key instead: no keystore, no password.
rem That APK, artifacts\Enigma.Tasks-X.Y.Z-debug-key.apk, is for your own phone, never for a release.
rem
rem Its help says the rest:
rem     powershell -NoProfile -Command "Get-Help .\packaging\android\android-signed-apk.ps1 -Full"

setlocal

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0android-signed-apk.ps1" %*

rem android-signed-apk.ps1's exit code is the script's, so a failed build fails the script.
exit /b %ERRORLEVEL%
