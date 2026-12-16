# PwfAuthConsoleClient 2.2.0

From the repository root, run the following command and enter your test app secret at the prompt.

```powershell
dotnet run --project PwfAuthConsoleClient/PwfAuthConsoleClient.vbproj -c Release
```

Run without arguments. Try `help`, `info`, `check`, then `key` or `account`. Use `heartbeat`, `variables` (increments `demo_runs`), `add-ons`, `unlock` and `file` during a session. Use `logout` or `quit` when done.

Use a test app for `register`, `trial`, `move`, `redeem` and `password`. Each requires confirmation. A move unlinks all devices and a password change ends account sessions. Use a new path when saving a verified file.

[Setup and screenshots](../README.md) · [Upgrade guide](../MIGRATION.md)
