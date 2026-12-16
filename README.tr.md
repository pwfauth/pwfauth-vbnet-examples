[English](README.md) · [العربية](README.ar.md) · **Türkçe** · [简体中文](README.zh-CN.md)

# PWF Auth · VB.NET ve C# örnekleri

Anahtarı kontrol etmekle oturum açmak arasındaki farkı VB.NET API Explorer ile görün. Aynı komutları VB.NET ve C# konsollarında deneyin.

[v2.2.0](https://github.com/pwfauth/pwfauth-vbnet-examples/releases/tag/v2.2.0) · [PWFAuth 1.11.1](https://www.nuget.org/packages/PWFAuth/1.11.1) · [Geçiş rehberi](MIGRATION.md) · [Müşteri portalı](https://pwfauth.com/customer) · [Video](https://youtu.be/9el-Mx-jdGo)

![Örnek verilerle Windows arayüzü](docs/api-explorer.png)

## Windows üzerinde çalıştırma

Windows · .NET 8 SDK · .NET Framework 4.8.1

Bir test uygulaması kullanın. Uygulamanın 64 haneli onaltılık App Secret değerini gizli alana girin veya işlem için `PWFAUTH_SECRET` değişkenini ayarlayın. Aynı uygulamaya ait bir test anahtarı ya da müşteri hesabı seçin. Oturum açmak bilgisayarı lisansa bağlayabilir.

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

## Deneyebileceğiniz işlemler

1. **Activation** bölümünde **Check key** cihaz hakkı kullanmadan lisansı kontrol eder. Oturum açmak için **Sign in on this PC** düğmesini veya kullanıcı adı ve parola için **Accounts** sekmesini seçin.
2. **App info** ile güncellemeleri kontrol edin. **Variables** ile örnek bir değer kaydedin. **Add-ons / files** bölümünde erişimi yenileyin, eklenti etkinleştirin veya adıyla bir dosya indirin.
3. Konsolda `help`, ardından `key` veya `account` yazın. `variables` komutu `demo_runs` değerini bir artırır. Çıkmak için `quit` yazın. Deneme başlatmak veya lisans taşımak için `YES` ile onay verin.

![Örnek verilerle Windows arayüzü](docs/files.png)

SDK, V2 yanıtlarının imzasını doğrular. Oturum açılınca düzenli denetimler başlar. Sunucu erişimi sonlandırdığında uygulama oturum ekranını kapatır. Destek için varsa sekiz haneli Support ID değerini paylaşın. Anahtarları, parolaları ve uygulama sırrını gizli tutun.

Lisans taşıma işlemi **tüm bağlı cihazların** bağlantısını keser. Onaylamadan önce bekleme süresini kontrol edin. Doğrulanan dosyalar seçtiğiniz konuma kaydedilir ve çalıştırılmaz.

## Çevrimdışı testler

```powershell
.\tests\test.ps1
```

[SDK](https://github.com/pwfauth/pwfauth-dotnet) · [PWF Auth](https://pwfauth.com/) · [YouTube](https://www.youtube.com/@pwfauth) · [MIT](LICENSE)
