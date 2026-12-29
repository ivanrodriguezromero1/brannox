# Brannox

Brannox is a hands-free voice assistant for Windows. You talk, it listens, does things on your PC and answers out loud.
There is no window: only a small icon in the system tray. Click it to turn Brannox on or off.

> "Brannox, search Google for how black holes work."
>
> Chrome opens by itself, the query is typed on screen, and Brannox replies: "Searching now, sir."

## How it works

1. **Listen.** While Brannox is on, the microphone stays open and only speech is kept (energy-based voice detection that adapts to the room noise). Half a second before the first loud sound is included, and one second of silence ends a request.
2. **Transcribe.** The audio goes to the Gemini API, which returns the text.
3. **Think.** The text goes to a Claude Code session that stays open in the background, so there is no start-up delay per request.
4. **Act.** Claude Code may run one of Brannox's AutoHotkey actions, and nothing else.
5. **Answer.** The answer is synthesized on the fly with a Microsoft Edge neural voice and played from memory. No audio is ever stored on disk.

The tray icon shows the state: gray off, green listening, amber thinking, blue speaking, red error.

## Speed

Measured on a Windows 10 laptop with an already open Claude Code session (model `haiku`):

- Plain answer: about 0.8 s per request.
- The background session is isolated from your own Claude Code setup: it loads only `agent/CLAUDE.md` as its system prompt, with no personal instructions, skills, MCP servers or hooks, low effort and extended thinking off. That is under 4,000 tokens of context.
- The Edge voice needs 1.5 to 2.7 s to return the first audio.

## Requirements

- Windows 10 or 11 with a microphone and speakers.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- [Claude Code](https://code.claude.com), installed with npm and already logged in.
- [AutoHotkey v2](https://www.autohotkey.com).
- Google Chrome.
- Python with [`edge-tts`](https://pypi.org/project/edge-tts/) 7.3.1 or newer: `pip install edge-tts`.
- A Gemini API key from [Google AI Studio](https://aistudio.google.com/apikey).

## Configuration

Everything is read from environment variables. Only the first one is required.

- `GEMINI_API_KEY`: your Gemini API key.
- `BRANNOX_GEMINI_MODEL`: transcription model, default `gemini-2.5-flash`.
- `BRANNOX_CLAUDE`: path to `claude.exe`, default `%APPDATA%\npm\node_modules\@anthropic-ai\claude-code\bin\claude.exe`.
- `BRANNOX_CLAUDE_MODEL`: Claude model, default `haiku`.
- `BRANNOX_EDGE_TTS`: path to the `edge-tts` executable, default `edge-tts` from `PATH`.
- `BRANNOX_VOICE`: Edge voice, default `en-GB-RyanNeural`.
- `BRANNOX_AUTOHOTKEY`: path to AutoHotkey v2, default `%LOCALAPPDATA%\Programs\AutoHotkey\v2\AutoHotkey64.exe`.
- `BRANNOX_CHROME`: path to Chrome, default `%ProgramFiles%\Google\Chrome\Application\chrome.exe`.
- `BRANNOX_AGENT_DIR`: folder with the agent instructions, default `agent` next to the executable.

## Run

```
dotnet build Brannox.sln -c Release
src\Brannox.Tray\bin\Release\net8.0-windows\Brannox.exe
```

Click the tray icon, wait for it to turn green and speak.

## Actions

Actions live in `agent/actions` as AutoHotkey v2 scripts. Claude Code is only allowed to run them through `bash actions/run.sh <action> <arguments>`, which accepts lowercase names and refuses anything that is not a script in that folder.

- `google-search <query>`: opens Chrome with its own profile in `%LOCALAPPDATA%\Brannox\chrome`, in English, on `google.com` with `hl=en&gl=us`, and types the query with a visible key delay.

To add an action, drop a new `<name>.ahk` into `agent/actions` and describe it in `agent/CLAUDE.md`.

## Project layout

The code follows ports and adapters (Clean Architecture):

- `src/Brannox.Core`: the conversation loop and the ports (`ISpeechInput`, `ISpeechToText`, `IAssistantBrain`, `IVoiceOutput`, `IStatusSink`). No external dependencies.
- `src/Brannox.Infrastructure`: the adapters: microphone and playback (NAudio), Gemini transcription, Edge voice, and the Claude Code session over `stream-json`.
- `src/Brannox.Tray`: the tray icon and the composition root.
- `agent`: the instructions, settings and actions of the background Claude Code session.

## Security notes

- The background Claude Code session runs with every hook disabled and can only use `Bash(bash actions/run.sh *)`. Any other tool is denied, because a non-interactive session cannot ask for permission.
- Your Gemini key never leaves your machine except in the request to Google, and it is never written to disk by Brannox.

## License

GPL-3.0. See [LICENSE](LICENSE).
