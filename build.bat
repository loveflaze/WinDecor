@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo.
echo === Сборка WinDecor ===
echo.
where dotnet >nul 2>nul
if errorlevel 1 (
  echo [!] Не найден .NET SDK.
  echo     Установите .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0
  echo     ^(раздел SDK, Windows x64^), затем запустите build.bat ещё раз.
  echo.
  pause
  exit /b 1
)
dotnet publish WinDecor.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
if errorlevel 1 (
  echo.
  echo [!] Сборка не удалась. Скопируйте красные строки с ошибками выше и отправьте их Claude.
  echo.
  pause
  exit /b 1
)
echo.
echo Готово! Файл: publish\WinDecor.exe
start "" explorer "%~dp0publish"
pause
