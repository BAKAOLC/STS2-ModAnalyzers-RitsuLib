@echo off
setlocal
pushd "%~dp0.." || exit /b 1
python "%~dp0release_modanalyzers.py" %*
set ERR=%ERRORLEVEL%
popd
exit /b %ERR%
