using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using PwfAuthWinFormsClient;

internal static class Smoke
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static Form1 form;
    static string folder;
    static int checks;

    static T Get<T>(string name) where T : Control =>
        (T)(typeof(Form1).GetProperty(name, Flags)?.GetValue(form) ?? typeof(Form1).GetField(name, Flags).GetValue(form));

    static object Call(string name, params object[] args) =>
        typeof(Form1).GetMethod(name, Flags).Invoke(form, args);

    static void Check(bool success, string label)
    {
        if (!success) throw new InvalidOperationException(label);
        checks++;
    }

    static void Capture(string name)
    {
        if (folder == null) return;
        Application.DoEvents();
        using (var image = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
            image.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        folder = args.Length == 1 ? args[0] : null;
        Environment.SetEnvironmentVariable("PWFAUTH_SECRET", null);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (form = new Form1 { ShowInTaskbar = false, Opacity = 0 })
        {
            form.Show();
            Application.DoEvents();
            Check((string)Call("Support","01234567") == "01234567", "Leading zero");
            Check((string)Call("Support","12345678x") != "12345678x", "Malformed support ID");
            Check(Get<TextBox>("txtBaseUrl").ReadOnly, "Fixed server");
            foreach (var name in new[] {"txtSecret","txtKey","txtAccKey","txtAccPass","txtResetKey","txtCurPass","txtNewPass","addKey"})
                Check(Get<TextBox>(name).UseSystemPasswordChar, name + " masked");
            Check(!Get<Button>("copyId").Enabled, "Support ID disabled");
            var tabs = Get<TabControl>("tabs");
            Check(tabs.TabCount == 6, "All tabs present");
            Capture("api-explorer");
            tabs.SelectedIndex = 5;
            Application.DoEvents();
            Capture("files");
            Check(!(bool)Call("SignedIn"), "File actions need a session");
            Get<TextBox>("txtAccPass").Text = "test only";
            Get<TextBox>("addKey").Text = "test only";
            Check(!(bool)Call("HasLifetime", PWFAuth.PwfResponse.Parse(@"{""user"":{}}")), "Missing expiry is unknown");
            Check((bool)Call("HasLifetime", PWFAuth.PwfResponse.Parse(@"{""user"":{""expires_at"":null}}")), "Explicit lifetime");
            Get<TextBox>("txtSecret").Text = new string('a',64);
            var owner = (PWFAuth.PwfClient)Call("GetClient");
            var ended = new PWFAuth.SessionEndedEventArgs("NETWORK_LOST", "private-reply");
            Call("Client_SessionEnded", new object(), ended);
            Check(Get<TextBox>("addKey").Text == "test only", "Ignore a previous session");
            Call("Client_SessionEnded", owner, ended);
            Check(!Get<TextBox>("txtLog").Text.Contains("private-reply"), "Private reply excluded");
            Check(Get<Label>("lblSession").Text.Contains("connection"), "Session ended message");
            Check(Get<TextBox>("txtAccPass").Text == "" && Get<TextBox>("addKey").Text == "", "Cleared on logout");
            Check(((string)Call("DescribeCode", "CLIENT_TOO_OLD")).Contains("latest"), "Old client");
            Check(((string)Call("DescribeCode", "NETWORK_LOST")).Contains("connection"), "Lost connection");
            form.Close();
        }
        Console.WriteLine(checks + " desktop checks passed.");
    }
}
