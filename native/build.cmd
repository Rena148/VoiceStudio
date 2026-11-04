@echo off
setlocal
if "%~2"=="" (echo Usage: build.cmd SDK_ROOT OUTPUT_DIRECTORY & exit /b 1)
if not exist "%~2" mkdir "%~2"
pushd "%~2"
cl /nologo /LD /MT /EHsc /std:c++17 /O2 /DRELEASE /I "%~1" "%~dp0VstBridge.cpp" "%~1\pluginterfaces\base\funknown.cpp" "%~1\pluginterfaces\base\coreiids.cpp" "%~1\pluginterfaces\base\ustring.cpp" "%~1\public.sdk\source\common\commoniids.cpp" "%~1\public.sdk\source\common\memorystream.cpp" "%~1\public.sdk\source\vst\vstinitiids.cpp" "%~1\public.sdk\source\vst\hosting\hostclasses.cpp" "%~1\public.sdk\source\vst\hosting\pluginterfacesupport.cpp" "%~1\public.sdk\source\vst\hosting\parameterchanges.cpp" "%~1\public.sdk\source\vst\utility\stringconvert.cpp" "%~1\public.sdk\source\common\commonstringconvert.cpp" /link user32.lib ole32.lib /OUT:VstBridge.dll /IMPLIB:VstBridge.lib
set result=%errorlevel%
popd
exit /b %result%
