@echo off
REM RunFix.bat
REM Runs a hand-written fix, Areas\<ConnectionName>\fixes\<FixName>.sql, against a legacy database.
REM Without "apply" it is a dry run: the fix runs in a transaction that is rolled back, and nothing
REM changes. With "apply", the dry run comes first, then you type the environment name to confirm, and
REM the fix runs again and is committed only if every statement changes as many rows as in the dry run.
REM The runner is identified from your Windows user name, matched to your LoginId in VIPER.
REM Output, saved to Output\<ConnectionName>\fixes\<Environment>\ next to this file, holds run.txt and
REM one CSV per result set, with text masked unless the fix lists the column under @safeText.
REM
REM Usage: RunFix.bat <ConnectionName> <Development|Test|Production> <FixName> [apply]
REM
REM Examples:
REM   RunFix.bat ClinicalScheduler Test 03-ServiceChief-duplicates
REM   RunFix.bat ClinicalScheduler Test 03-ServiceChief-duplicates apply

setlocal

if "%~1"=="" goto :usage
if "%~3"=="" goto :usage

set "ASPNETCORE_ENVIRONMENT="
if /i "%~2"=="Development" set "ASPNETCORE_ENVIRONMENT=Development"
if /i "%~2"=="Test" set "ASPNETCORE_ENVIRONMENT=Test"
if /i "%~2"=="Production" set "ASPNETCORE_ENVIRONMENT=Production"

if not defined ASPNETCORE_ENVIRONMENT goto :usage

set "APPLY_ARG="
if /i "%~4"=="apply" set "APPLY_ARG=--apply"
if not "%~4"=="" if not defined APPLY_ARG goto :usage
if not "%~5"=="" goto :usage

pushd "%~dp0"
dotnet run --project LegacyMigration.csproj --configuration Release -- fix --connection "%~1" --fix "%~3" %APPLY_ARG%
set "EXIT_CODE=%ERRORLEVEL%"
popd

echo.
if %EXIT_CODE% EQU 0 (
    echo Fix run completed. Check above for "Saved to:", which gives the output folder, or "OUTPUT NOT SAVED".
    exit /b 0
)
if %EXIT_CODE% EQU 2 (
    echo Stopped without committing, so nothing was changed. Check above for "Saved to:", which gives the output folder, or "OUTPUT NOT SAVED".
    exit /b 0
)
if %EXIT_CODE% EQU 3 (
    echo The fix was committed, but its verify section failed. See the details above.
    exit /b 3
)
if %EXIT_CODE% EQU 4 (
    echo The commit failed and may or may not have taken effect. Run the fix again as a dry run to see what is left to change.
    exit /b 4
)
if %EXIT_CODE% EQU 5 (
    echo The run finished, but its output wasn't saved. If you applied the fix, it may already be committed. Copy the summary above before closing this window.
    exit /b 5
)
echo Fix not completed ^(error code %EXIT_CODE%^). See the details above.
exit /b %EXIT_CODE%

:usage
echo Usage: RunFix.bat ^<ConnectionName^> ^<Development^|Test^|Production^> ^<FixName^> [apply]
echo.
echo Examples: RunFix.bat ClinicalScheduler Test 03-ServiceChief-duplicates
echo           RunFix.bat ClinicalScheduler Test 03-ServiceChief-duplicates apply
exit /b 1
