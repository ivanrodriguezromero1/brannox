# Brannox

Brannox is a hands-free voice assistant for Windows. You talk, and it listens, gets things done on your PC, and answers out loud.
There's no window, just an icon in the taskbar and another one next to the clock. Click either one to turn Brannox on or off.
Brannox only answers when you call it by name. It ignores everything else it hears.

> "Brannox, search Google for how black holes work."
>
> Chrome opens on its own, the query gets typed on screen, and Brannox replies: "Searching now, sir."

## How it works

1. **Listen.** While Brannox is on, the microphone stays open and only speech is kept, using energy-based voice detection that adapts to the noise in the room. It includes the half second before the first loud sound, and one second of silence ends a request. Sounds without the pitch of a human voice, like typing, are dropped right away.
2. **Transcribe.** The audio goes to the Gemini API, which returns the text. If it doesn't start with something that sounds like "Brannox", it's ignored. You can also say just "Brannox" and make your request within the next ten seconds.
3. **Think.** The text goes to a Claude Code session that stays open in the background, so there's no startup delay on each request.
4. **Act.** Claude Code can run one of Brannox's AutoHotkey actions, and nothing else.
5. **Answer.** The answer is synthesized on the fly with a Microsoft Edge neural voice and played from memory. Audio is never saved to disk.

The icon color shows what's going on: gray is off, green is listening, amber is thinking, blue is speaking, and red is an error.

## Logs

Errors never pop up on screen. Everything Brannox does is written as JSON lines to `%LOCALAPPDATA%\Brannox\logs\brannox-<date>.jsonl`, one file per day, kept for seven days: requests, actions, answers, errors, and how long each step took. Speech that wasn't meant for Brannox is logged without its text.

## Speed

Measured on a Windows 10 laptop with the Claude Code session already open (model `haiku`):

- A plain answer takes about 0.8 s per request.
- The background session is isolated from your own Claude Code setup. It loads only `agent/CLAUDE.md` as its system prompt, with no personal instructions, skills, MCP servers, or hooks, and it runs at low effort with extended thinking off. That adds up to less than 4,000 tokens of context.
- The Edge voice takes 1.5 to 2.7 s to return the first audio.

## Requirements

- Windows 10 or 11 with a microphone and speakers.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- [Claude Code](https://code.claude.com), installed with npm and already logged in.
- [AutoHotkey v2](https://www.autohotkey.com).
- Google Chrome.
- Python with [`edge-tts`](https://pypi.org/project/edge-tts/) 7.3.1 or newer: `pip install edge-tts`.
- A Gemini API key from [Google AI Studio](https://aistudio.google.com/apikey).

## Configuration

All settings come from environment variables. Only the first one is required.

- `GEMINI_API_KEY`: your Gemini API key.
- `BRANNOX_GEMINI_MODEL`: transcription model, default `gemini-2.5-flash`.
- `BRANNOX_CLAUDE`: path to `claude.exe`, default `%APPDATA%\npm\node_modules\@anthropic-ai\claude-code\bin\claude.exe`.
- `BRANNOX_CLAUDE_MODEL`: Claude model, default `haiku`.
- `BRANNOX_EDGE_TTS`: path to the `edge-tts` executable, default `edge-tts` from `PATH`.
- `BRANNOX_VOICE`: Edge voice, default `en-GB-RyanNeural`.
- `BRANNOX_AUTOHOTKEY`: path to AutoHotkey v2, default `%LOCALAPPDATA%\Programs\AutoHotkey\v2\AutoHotkey64.exe`.
- `BRANNOX_CHROME`: path to Chrome, default `%ProgramFiles%\Google\Chrome\Application\chrome.exe`.
- `BRANNOX_AGENT_DIR`: folder with the agent instructions, default `agent` next to the executable.
- `BRANNOX_LOG_DIR`: folder for the logs, default `%LOCALAPPDATA%\Brannox\logs`.

## Run

```
dotnet build Brannox.sln -c Release
src\Brannox.Tray\bin\Release\net8.0-windows\Brannox.exe
```

Click the icon, wait for it to turn green, and start talking. Only one copy of Brannox runs at a time, and `Brannox.exe --exit` shuts it down cleanly.

## Actions

Actions live in `agent/actions` as AutoHotkey v2 scripts. Claude Code can only run them through `bash actions/run.sh <action> <arguments>`, which accepts lowercase names and rejects anything that isn't a script in that folder.

- `google-search <query>`: opens Chrome with its own profile in `%LOCALAPPDATA%\Brannox\chrome`, in English, on `google.com` with `hl=en&gl=us`, and types the query one key at a time so you can see it.

To add an action, drop a new `<name>.ahk` into `agent/actions` and describe it in `agent/CLAUDE.md`.

## Project layout

The code follows ports and adapters (Clean Architecture):

- `src/Brannox.Core`: the conversation loop, voice detection, the wake name, and the ports (`ISpeechInput`, `ISpeechToText`, `IAssistantBrain`, `IVoiceOutput`, `IStatusSink`, `IActivityLog`). No external dependencies.
- `src/Brannox.Infrastructure`: the adapters for the microphone and playback (NAudio), Gemini transcription, the Edge voice, and the Claude Code session over `stream-json`.
- `src/Brannox.Tray`: the taskbar and tray icons, plus the composition root.
- `agent`: the instructions, settings, and actions for the background Claude Code session.

## Security and privacy

- The background Claude Code session runs with every hook disabled and can only use `Bash(bash actions/run.sh *)`. Any other tool is denied, because a non-interactive session can't ask for permission.
- Your Gemini key never leaves your machine except in the request to Google, and Brannox never writes it to disk.
- While Brannox is on, any speech the microphone picks up is sent to Gemini to be transcribed, even when it wasn't meant for Brannox. Turn it off when you don't want that.

## License

GPL-3.0. See [LICENSE](LICENSE).
