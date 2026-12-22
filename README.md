# VietFlow V1 – Experimental Windows Vietnamese input prototype

Target: Windows 10/11 x64, .NET 9 WinForms.

## Current prototype scope
- System tray application.
- Global low-level keyboard hook.
- Toggle with Ctrl+Shift+F12.
- Experimental Telex-like vowel transforms: aa/aw/ee/oo/ow/uw/dd.
- Experimental tone keys: J/K/L/;/apostrophe.
- Backspace rebuilds the current composition.
- Space/Enter commits the current word.

## Important limitations
This is an early prototype, not a production Vietnamese IME:
- It is not a Windows Text Services Framework (TSF) IME.
- It rewrites the current word using synthetic Backspace + Unicode input. Some applications may not handle this reliably.
- Tone placement is a heuristic and needs a comprehensive Vietnamese orthography test suite.
- English/code conflict detection is incomplete. Use the toggle/bypass in code editors and do not use it for critical data.
- No installer is included yet; the GitHub Actions workflow produces a self-contained publish artifact, not a signed installer.
- Do not run elevated unless required. A non-elevated process cannot reliably inject into elevated applications.

## Build on Windows
Install .NET 9 SDK, then run:

```powershell
dotnet publish .\VietFlow\VietFlow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\artifacts\VietFlow
```

Run `artifacts\VietFlow\VietFlow.exe`.

## Build through GitHub Actions
Push this project to a GitHub repository. The workflow `.github/workflows/build-windows.yml` builds on a Windows runner. Download the `VietFlow-Windows-x64` artifact from the Actions run.

## Next engineering steps
1. Replace the heuristic with syllable parser + unit tests.
2. Add robust handling for keyboard layout, dead keys, IME and focus changes.
3. Add per-application exclusions and configurable shortcuts.
4. Move to TSF for production-grade integration.
5. Add installer, signing and Windows 10/11 test matrix.
