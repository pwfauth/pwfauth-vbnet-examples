**English** · [العربية](README.ar.md) · [Türkçe](README.tr.md) · [简体中文](README.zh-CN.md)

# PWF Auth · VB.NET and C# examples

Start with the VB.NET API Explorer to see how a license check differs from signing in. The two console clients let you try the same commands in VB.NET and C#.

[v2.2.0](https://github.com/pwfauth/pwfauth-vbnet-examples/releases/tag/v2.2.0) · [PWFAuth 1.11.1](https://www.nuget.org/packages/PWFAuth/1.11.1) · [Upgrade guide](MIGRATION.md) · [Customer portal](https://pwfauth.com/customer) · [Video guide](https://youtu.be/9el-Mx-jdGo)

![Windows UI with sample data](docs/api-explorer.png)

## Run on Windows

Windows · .NET 8 SDK · .NET Framework 4.8.1

Use a test app. Enter its 64-character hexadecimal app secret in the masked field or set `PWFAUTH_SECRET` for the process. Use a test key or customer account from the same app. Signing in can link this PC to a license.

[PwfAuthWinFormsClient](PwfAuthWinFormsClient/) · .NET 8

```powershell
dotnet run --project PwfAuthWinFormsClient/PwfAuthWinFormsClient.vbproj -c Release
```

[PwfAuthConsoleClient](PwfAuthConsoleClient/) · .NET 8

```powershell
dotnet run --project PwfAuthConsoleClient/PwfAuthConsoleClient.vbproj -c Release
```

[PwfAuthCSharpClient](PwfAuthCSharpClient/) · .NET Framework 4.8.1

```powershell
dotnet run --project PwfAuthCSharpClient/PwfAuthCSharpClient.csproj -c Release
```

## What to try

1. In **Activation**, choose **Check key** to check a license without taking a seat. Choose **Sign in on this PC** to open a session, or use **Accounts** for a username and password.
2. Check **App info** for updates. Use **Variables** to edit a test value. In **Add-ons / files**, refresh access, redeem an add-on key or download a resource by name.
3. In either console, type `help`, then `key` or `account`. The `variables` command increments `demo_runs`. Enter `quit` to exit. You must type `YES` to confirm actions such as starting a trial or moving a license.

![Windows UI with sample data](docs/files.png)

The SDK verifies signed V2 replies and starts sending heartbeats after the sample signs in. The app closes the session view if the server ends access. For support, share the eight-digit Support ID when available. Keep passwords, keys and app secrets private.

A device move disconnects **every device** on that license. Check the cooldown and confirm only if you intend to move it. Downloaded files are verified and saved on request. The sample never runs them.

## Offline checks

```powershell
.\tests\test.ps1
```

[SDK](https://github.com/pwfauth/pwfauth-dotnet) · [PWF Auth](https://pwfauth.com/) · [YouTube](https://www.youtube.com/@pwfauth) · [MIT](LICENSE)
