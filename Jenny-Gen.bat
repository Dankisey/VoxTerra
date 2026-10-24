@echo off
pushd %~dp0
dotnet .\Jenny\Jenny\Jenny.Generator.Cli.dll %*
popd
