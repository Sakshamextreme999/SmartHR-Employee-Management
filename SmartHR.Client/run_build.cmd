@echo off
cd /d "c:\Users\saksh\OneDrive\Desktop\SmartHR\SmartHR.Client"
node "node_modules\@angular\cli\bin\ng.js" build --configuration development > build_out.txt 2>&1
echo Exit: %ERRORLEVEL%
