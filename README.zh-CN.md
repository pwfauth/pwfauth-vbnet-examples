[English](README.md) · [العربية](README.ar.md) · [Türkçe](README.tr.md) · **简体中文**

# PWF Auth · VB.NET 和 C# 示例

从 VB.NET API Explorer 开始，了解检查许可证与登录的区别。两个控制台客户端支持相同的命令，便于对照 VB.NET 和 C# 实现。

[v2.2.0](https://github.com/pwfauth/pwfauth-vbnet-examples/releases/tag/v2.2.0) · [PWFAuth 1.11.1](https://www.nuget.org/packages/PWFAuth/1.11.1) · [升级指南](MIGRATION.md) · [客户门户](https://pwfauth.com/customer) · [视频教程](https://youtu.be/9el-Mx-jdGo)

![使用示例数据的 Windows 界面](docs/api-explorer.png)

## 在 Windows 上运行

Windows · .NET 8 SDK · .NET Framework 4.8.1

请使用测试应用。在隐藏输入框中输入 64 位十六进制应用密钥，或为当前进程设置 `PWFAUTH_SECRET`。使用同一应用下的测试许可证或客户账号。登录可能会将此电脑绑定到许可证。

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

## 操作步骤

1. 在 **Activation** 中选择 **Check key**，检查许可证而不占用设备名额。选择 **Sign in on this PC** 开始会话，或在 **Accounts** 中使用用户名和密码登录。
2. 在 **App info** 中检查更新，在 **Variables** 中保存测试值。打开 **Add-ons / files** 即可刷新权限、兑换附加功能或按名称下载资源。
3. 在控制台中输入 `help`，然后输入 `key` 或 `account`。`variables` 会递增 `demo_runs`。输入 `quit` 退出。开始试用或迁移许可证等操作需要输入 `YES` 确认。

![使用示例数据的 Windows 界面](docs/files.png)

SDK 会验证 V2 响应签名。登录后，示例程序会定期发送心跳。服务器终止访问时，程序会关闭会话视图。寻求帮助时可以提供八位 Support ID。请妥善保管密码、许可证和应用密钥。

迁移许可证会解除**所有已关联设备**的绑定。确认前请查看冷却时间。程序会验证下载内容，并按你的选择保存文件，不会执行文件。

## 离线测试

```powershell
.\tests\test.ps1
```

[SDK](https://github.com/pwfauth/pwfauth-dotnet) · [PWF Auth](https://pwfauth.com/) · [YouTube](https://www.youtube.com/@pwfauth) · [MIT](LICENSE)
