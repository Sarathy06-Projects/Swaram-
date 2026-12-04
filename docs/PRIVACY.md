# Privacy

The current desktop shell records audio only after the user presses Start, stops after five minutes, and stores the WAV in the current user's local application data directory. Pressing Cancel stops the capture and deletes that file. Pressing Stop finalizes and retains it locally; there is not yet a transcription or cleanup workflow, so users should manually remove recordings from `%LOCALAPPDATA%\Svaram\recordings` during this scaffold phase.

No audio is uploaded by this version. No transcript is produced or stored. A future release must obtain explicit consent for cloud processing, upload only after Stop, avoid permanent audio retention by default, make history opt-in, and provide controls for deletion and retention.
