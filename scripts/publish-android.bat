@echo off
rem Builds the release APK of Enigma tasks, signed with the release key, from a cmd prompt: it runs
rem publish-android.ps1, beside this script, with no PowerShell execution policy in the way.
rem
rem publish-android.ps1 cleans the repository (git clean -dxf: every file git does not track is
rem deleted, keystores kept; an untracked file that is not ignored stops it unless -Force is given,
rem and this script passes its arguments on), asks for the keystore password unless
rem ENIGMA_TASKS_KEY_PASS is set, and publishes the APK signed with the release key, to
rem
rem     src\Enigma.Tasks.Android\bin\Release\net10.0-android\publish\io.github.enigmalibs.mobiletasks-Signed.apk
rem
rem publish-android.bat -DebugKey signs with the SDK's debug key instead: no keystore, no password. That
rem APK is for your own phone, never for a release.
rem
rem Its help says the rest: powershell -NoProfile -Command "Get-Help .\scripts\publish-android.ps1 -Full"

setlocal

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish-android.ps1" %*

rem publish-android.ps1's exit code is the script's, so a failed build fails the script.
exit /b %ERRORLEVEL%
