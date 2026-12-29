@echo off
cd /d "%~dp0"
if exist publicado rmdir /s /q publicado
dotnet publish Antibioticos.vbproj -c Release -r win-x64 --self-contained true -o publicado || goto error
"%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" Instalador.iss || goto error
echo.
echo Instalador listo en la carpeta Salida
pause
exit /b 0
:error
echo No se pudo crear el instalador. Revisa el mensaje de arriba.
pause
exit /b 1
