using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using PWFAuth;

internal static class Program
{
    static string Read(string label, bool hidden = false)
    {
        Console.Write(label + ": ");
        if (!hidden || Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var text = new StringBuilder();
        while (true)
        {
            var k = Console.ReadKey(true);
            if (k.Key == ConsoleKey.Enter) { Console.WriteLine(); return text.ToString(); }
            if (k.Key == ConsoleKey.Backspace && text.Length > 0) text.Length--;
            if (!char.IsControl(k.KeyChar)) text.Append(k.KeyChar);
        }
    }

    static bool Confirm(string warning) => Read(warning + " Type YES to confirm") == "YES";

    static string Reason(string code)
    {
        switch (code)
        {
            case "CLIENT_TOO_OLD": return "Install the latest build.";
            case "NETWORK_LOST": return "Session lost. Check your connection.";
            case "CLOCK_SKEW": return "Check your system clock.";
            case "NOT_FOUND": return "Check the file name and your access to it.";
            default: return Regex.IsMatch(code ?? "", @"\A[A-Z_]{2,40}\z") ? code.Replace('_',' ') : "Request refused";
        }
    }

    static bool Report(PwfResponse reply)
    {
        Console.WriteLine(reply == null ? "No reply." : reply.Success ? "Done." : Reason(reply.ErrorCode));
        return reply != null && reply.Success;
    }

    static void Help()
    {
        Console.WriteLine("PWF Auth   /   C# console 2.2.0   /   SDK 1.11.1");
        Console.WriteLine("Customer portal    https://pwfauth.com/customer");
        Console.WriteLine("  info    check    key    account    register    trial    move");
        Console.WriteLine("  redeem    password    heartbeat    variables    add-ons    unlock");
        Console.WriteLine("  file    logout    help    quit");
        Console.WriteLine("Use a test app. Signing in may link this device.");
    }

    static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Help();
        if (args.Length != 0) return;
        var secret = Environment.GetEnvironmentVariable("PWFAUTH_SECRET") ?? Read("App secret", true);
        if (!Regex.IsMatch(secret.Trim(), @"\A[0-9a-fA-F]{64}\z"))
        { Console.WriteLine("Enter the 64 hexadecimal characters from App settings."); Environment.ExitCode = 1; return; }
        using (var client = new PwfClient(secret.Trim()))
        {
            client.SessionEnded += (s,e) => Console.WriteLine("\nSigned out. " + Reason(e.ErrorCode));
            client.AddonsChanged += (s,e) => Console.WriteLine("\nAdd-ons changed. Use add-ons to refresh.");
            while (true)
            {
                string cmd = Read(client.IsSignedIn ? "Signed in" : "Signed out").Trim().ToLowerInvariant();
                if (cmd == "quit" || cmd == "") break;
                try { await Run(client, cmd); }
                catch (PwfRefusedException ex) { Console.WriteLine(Reason(ex.ErrorCode)); }
                catch (PwfSecurityException) { Console.WriteLine("Reply or file verification failed."); }
                catch (PwfCryptoException) { Console.WriteLine("Encrypted reply refused. Check the app secret."); }
                catch (PwfHardwareIdException) { Console.WriteLine("No stable device ID on this PC."); }
                catch (IOException) { Console.WriteLine("Choose a new, writable file path."); }
                catch (Exception) { Console.WriteLine("Request failed. Check your input, permissions and connection."); }
            }
            try { if (client.IsSignedIn) await client.LogoutAsync(); }
            catch (Exception) { Console.WriteLine("Signed out locally. The server session will time out."); }
        }
    }

    static async Task Run(PwfClient client, string cmd)
    {
        switch (cmd)
        {
            case "help": Help(); break;
            case "info":
                var info = await client.GetAppInfoAsync();
                if (Report(info) && info.TryGetProperty("app", out var app))
                    Console.WriteLine(app.GetProperty("name").GetString() + "  " + app.GetProperty("version").GetString());
                break;
            case "check":
                var check = await client.CheckKeyAsync(Read("License key", true));
                if (Report(check)) Console.WriteLine(check.GetBoolean("valid",false) ? "Valid" : "Invalid");
                break;
            case "key":
            case "account":
            case "trial":
                if (client.IsSignedIn) { Console.WriteLine("Log out first."); break; }
                PwfResponse login;
                if (cmd == "account") login = await client.AccountLoginAsync(Read("Username"),Read("Password",true));
                else if (cmd == "trial")
                {
                    if (!Confirm("Use this device’s trial and sign in?")) break;
                    var trial = await client.CreateTrialAsync();
                    if (!Report(trial)) break;
                    login = await client.LoginAsync(trial.GetString("trial_key"));
                }
                else login = await client.LoginAsync(Read("License key",true));
                if (!Report(login)) break;
                if (!client.IsSignedIn) throw new PwfSecurityException("Missing session");
                client.StartHeartbeat();
                Console.WriteLine("Heartbeat every " + client.HeartbeatIntervalSeconds + "s");
                if (Regex.IsMatch(client.SupportId ?? "", @"\A[0-9]{8}\z")) Console.WriteLine("Support ID   " + client.SupportId);
                if (login.TryGetProperty("user", out var user))
                    Console.WriteLine("Expires   " + (user.GetProperty("expires_at").GetString() ?? "Lifetime"));
                break;
            case "move":
                if (client.IsSignedIn) { Console.WriteLine("Log out first."); break; }
                if (Confirm("Unlink all devices on this license? A cooldown applies."))
                    if (Report(await client.ResetHardwareIdAsync(Read("License key",true)))) Console.WriteLine("Use key to sign in on this PC.");
                break;
            case "register":
                var name = Read("Username");
                var pass = Read("Password",true);
                var email = Read("Email");
                var spare = Read("Optional unused key (consumed on registration)",true);
                if (Confirm("Create this customer account?"))
                    Report(spare == "" ? await client.RegisterAccountAsync(name,pass,email)
                        : await client.RegisterAccountWithKeyAsync(name,pass,spare,email));
                break;
            case "redeem":
                if (Confirm("Use up a key and add its time to an account?"))
                    Report(await client.RedeemKeyAsync(Read("Username"),Read("Password",true),Read("Unused key",true)));
                break;
            case "password":
                if (Confirm("Change the password and sign out all account sessions?"))
                    Report(await client.ChangeAccountPasswordAsync(Read("Username"),Read("Current password",true),Read("New password",true)));
                break;
            default:
                if (!client.IsSignedIn) { Console.WriteLine("Sign in first or type help."); break; }
                switch (cmd)
                {
                    case "heartbeat": Report(await client.HeartbeatAsync()); break;
                    case "variables":
                        int.TryParse(await client.GetVariableAsync("demo_runs"), out int runs);
                        if (runs < 0 || runs == int.MaxValue) runs = 0;
                        await client.SetVariableAsync("demo_runs", (runs + 1).ToString());
                        Console.WriteLine("demo_runs updated. Variable count   " + (await client.GetVariablesAsync()).Count);
                        break;
                    case "add-ons":
                        var items = await client.GetAddonsAsync();
                        Console.WriteLine("Active add-ons   " + items.Count);
                        foreach (var item in items) Console.WriteLine(item.Name + "   /   " + item.Code);
                        break;
                    case "unlock":
                        if (Confirm("Redeem an add-on key?"))
                            Console.WriteLine((await client.RedeemAddonAsync(Read("Add-on key",true))).Name);
                        break;
                    case "file":
                        var data = await client.GetResourceAsync(Read("Resource name"));
                        string path = Read("New local path (blank to cancel)");
                        if (path.Length == 0 || !client.IsSignedIn) break;
                        using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                            stream.Write(data, 0, data.Length);
                        Console.WriteLine("Verified file saved.");
                        break;
                    case "logout": Report(await client.LogoutAsync()); break;
                    default: Help(); break;
                }
                break;
        }
    }
}
