@echo off
rem Reconstruit les deux scenes puis lance les deux verifications automatiques. Unity doit etre ferme.
set P=%~dp0
set U="C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe"
if not exist "%P%Logs" mkdir "%P%Logs"
del "%P%Logs\fin.txt" 2>nul
echo 1/3 Construction des deux scenes...
%U% -batchmode -projectPath "%P%." -executeMethod TrameBuilder.ConstruireTout -quit -logFile "%P%Logs\construction.log"
echo 2/3 Verification de la scene sans RA (une fenetre Unity s'ouvre une quarantaine de secondes)...
%U% -projectPath "%P%." -executeMethod TrameCheck.SansRA -logFile "%P%Logs\verification_sans_ra.log"
echo 3/3 Verification de la scene avec RA, sans camera...
%U% -projectPath "%P%." -executeMethod TrameCheckRA.RA -logFile "%P%Logs\verification_ra.log"
echo FIN > "%P%Logs\fin.txt"
echo Termine.
