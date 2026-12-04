# Testing

## Automated checks

```powershell
dotnet test .\Svaram.slnx
Set-Location .\backend
npm run lint
npm run typecheck
npm run build
```

Desktop unit tests cover the recording-duration policy. Audio hardware, microphone permission handling, encoding quality, interruption recovery, and temporary-file policy still require Windows device testing.

## Manual checks required

- Record, stop, and cancel with an attached microphone; verify the five-minute stop and that no network request occurs.
- Confirm cancelled audio is deleted and stopped audio is readable WAV.
- Test microphone disconnection, permission denial, app shutdown while recording, multiple display/DPI settings, and accessibility.
- Once transcription exists, test Tamil, English, Hindi, and Tamil-English speech against real Deepgram responses.
- Test Unicode insertion in representative applications; do not claim universal insertion without testing.
- Test concurrent quota reservations, duplicate completion, token expiry, and failure refunds against an isolated database branch.
