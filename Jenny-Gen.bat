@echo off
rem Запуск кодогенератора Entitas (Jenny). Конфиг — Jenny.properties в корне проекта.
pushd %~dp0
dotnet .\Jenny\Jenny\Jenny.Generator.Cli.dll %*
popd
