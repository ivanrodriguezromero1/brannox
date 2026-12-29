#Requires AutoHotkey v2.0
#SingleInstance Off

query := ""
for word in A_Args
    query .= (query = "" ? "" : " ") word
if (query = "")
    ExitApp 2

chrome := EnvGet("BRANNOX_CHROME")
if (chrome = "")
    chrome := EnvGet("ProgramFiles") "\Google\Chrome\Application\chrome.exe"
profile := EnvGet("LOCALAPPDATA") "\Brannox\chrome"

SetTitleMatchMode 3
Run('"' chrome '" --user-data-dir="' profile '" --lang=en-US --accept-lang=en-US --no-first-run --no-default-browser-check --new-window "https://www.google.com/?hl=en&gl=us"')
if !WinWaitActive("Google - Google Chrome", , 20)
    ExitApp 1

Sleep 1200
SetKeyDelay 65, 15
SendEvent "{Text}" query
Sleep 400
SendEvent "{Enter}"
ExitApp 0
