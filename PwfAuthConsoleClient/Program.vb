Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions
Imports PWFAuth

Module Program
    Private Function Read(label As String, Optional hidden As Boolean = False) As String
        Console.Write(label & ": ")
        If Not hidden OrElse Console.IsInputRedirected Then Return If(Console.ReadLine(), "")
        Dim text As New StringBuilder()
        Do
            Dim k = Console.ReadKey(True)
            If k.Key = ConsoleKey.Enter Then
                Console.WriteLine()
                Return text.ToString()
            End If
            If k.Key = ConsoleKey.Backspace AndAlso text.Length > 0 Then text.Length -= 1
            If Not Char.IsControl(k.KeyChar) Then text.Append(k.KeyChar)
        Loop
    End Function

    Private Function Confirm(warning As String) As Boolean
        Return Read(warning & " Type YES to confirm") = "YES"
    End Function

    Private Function Reason(code As String) As String
        Select Case code
            Case "CLIENT_TOO_OLD" : Return "Install the latest build."
            Case "NETWORK_LOST" : Return "Session lost. Check your connection."
            Case "CLOCK_SKEW" : Return "Check your system clock."
            Case "NOT_FOUND" : Return "Check the file name and your access to it."
            Case Else : Return If(Regex.IsMatch(If(code, ""), "\A[A-Z_]{2,40}\z"), code.Replace("_", " "), "Request refused")
        End Select
    End Function

    Private Function Report(reply As PwfResponse) As Boolean
        Console.WriteLine(If(reply Is Nothing, "No reply.", If(reply.Success, "Done.", Reason(reply.ErrorCode))))
        Return reply IsNot Nothing AndAlso reply.Success
    End Function

    Private Sub Help()
        Console.WriteLine("PWF Auth   /   VB.NET console 2.2.0   /   SDK 1.11.1")
        Console.WriteLine("Customer portal    https://pwfauth.com/customer")
        Console.WriteLine("  info    check    key    account    register    trial    move")
        Console.WriteLine("  redeem    password    heartbeat    variables    add-ons    unlock")
        Console.WriteLine("  file    logout    help    quit")
        Console.WriteLine("Use a test app. Signing in may link this device.")
    End Sub

    Sub Main(args As String())
        Console.OutputEncoding = Encoding.UTF8
        Help()
        If args.Length = 0 Then ConsoleLoop().GetAwaiter().GetResult()
    End Sub

    Private Async Function ConsoleLoop() As Task
        Dim secret = If(Environment.GetEnvironmentVariable("PWFAUTH_SECRET"), Read("App secret", True))
        If Not Regex.IsMatch(secret.Trim(), "\A[0-9a-fA-F]{64}\z") Then
            Console.WriteLine("Enter the 64 hexadecimal characters from App settings.")
            Environment.ExitCode = 1
            Return
        End If
        Using client As New PwfClient(secret.Trim())
            AddHandler client.SessionEnded, Sub(s,e) Console.WriteLine(vbCrLf & "Signed out. " & Reason(e.ErrorCode))
            AddHandler client.AddonsChanged, Sub(s,e) Console.WriteLine(vbCrLf & "Add-ons changed. Use add-ons to refresh.")
            Do
                Dim cmd = Read(If(client.IsSignedIn, "Signed in", "Signed out")).Trim().ToLowerInvariant()
                If cmd = "quit" OrElse cmd = "" Then Exit Do
                Try
                    Await Run(client, cmd)
                Catch ex As PwfRefusedException
                    Console.WriteLine(Reason(ex.ErrorCode))
                Catch ex As PwfSecurityException
                    Console.WriteLine("Reply or file verification failed.")
                Catch ex As PwfCryptoException
                    Console.WriteLine("Encrypted reply refused. Check the app secret.")
                Catch ex As PwfHardwareIdException
                    Console.WriteLine("No stable device ID on this PC.")
                Catch ex As IOException
                    Console.WriteLine("Choose a new, writable file path.")
                Catch ex As Exception
                    Console.WriteLine("Request failed. Check your input, permissions and connection.")
                End Try
            Loop
            Try
                If client.IsSignedIn Then Await client.LogoutAsync()
            Catch ex As Exception
                Console.WriteLine("Signed out locally. The server session will time out.")
            End Try
        End Using
    End Function

    Private Async Function Run(client As PwfClient, cmd As String) As Task
        Select Case cmd
            Case "help"
                Help()
            Case "info"
                Dim info = Await client.GetAppInfoAsync()
                Dim app As System.Text.Json.JsonElement
                If Report(info) AndAlso info.TryGetProperty("app", app) Then
                    Console.WriteLine(app.GetProperty("name").GetString() & "  " & app.GetProperty("version").GetString())
                End If
            Case "check"
                Dim check = Await client.CheckKeyAsync(Read("License key", True))
                If Report(check) Then Console.WriteLine(If(check.GetBoolean("valid", False), "Valid", "Invalid"))
            Case "key", "account", "trial"
                If client.IsSignedIn Then Console.WriteLine("Log out first.") : Return
                Dim login As PwfResponse
                If cmd = "account" Then
                    login = Await client.AccountLoginAsync(Read("Username"), Read("Password", True))
                ElseIf cmd = "trial" Then
                    If Not Confirm("Use this device’s trial and sign in?") Then Return
                    Dim trial = Await client.CreateTrialAsync()
                    If Not Report(trial) Then Return
                    login = Await client.LoginAsync(trial.GetString("trial_key"))
                Else
                    login = Await client.LoginAsync(Read("License key", True))
                End If
                If Not Report(login) Then Return
                If Not client.IsSignedIn Then Throw New PwfSecurityException("Missing session")
                client.StartHeartbeat()
                Console.WriteLine("Heartbeat every " & client.HeartbeatIntervalSeconds & "s")
                If Regex.IsMatch(If(client.SupportId, ""), "\A[0-9]{8}\z") Then Console.WriteLine("Support ID   " & client.SupportId)
                Dim user As System.Text.Json.JsonElement
                If login.TryGetProperty("user", user) Then Console.WriteLine("Expires   " & If(user.GetProperty("expires_at").GetString(), "Lifetime"))
            Case "move"
                If client.IsSignedIn Then Console.WriteLine("Log out first.") : Return
                If Confirm("Unlink all devices on this license? A cooldown applies.") Then
                    If Report(Await client.ResetHardwareIdAsync(Read("License key", True))) Then Console.WriteLine("Use key to sign in on this PC.")
                End If
            Case "register"
                Dim name = Read("Username")
                Dim pass = Read("Password", True)
                Dim email = Read("Email")
                Dim spare = Read("Optional unused key (consumed on registration)", True)
                If Confirm("Create this customer account?") Then
                    If spare = "" Then
                        Report(Await client.RegisterAccountAsync(name, pass, email))
                    Else
                        Report(Await client.RegisterAccountWithKeyAsync(name, pass, spare, email))
                    End If
                End If
            Case "redeem"
                If Confirm("Use up a key and add its time to an account?") Then
                    Report(Await client.RedeemKeyAsync(Read("Username"), Read("Password", True), Read("Unused key", True)))
                End If
            Case "password"
                If Confirm("Change the password and sign out all account sessions?") Then
                    Report(Await client.ChangeAccountPasswordAsync(Read("Username"), Read("Current password", True), Read("New password", True)))
                End If
            Case Else
                If Not client.IsSignedIn Then Console.WriteLine("Sign in first or type help.") : Return
                Select Case cmd
                    Case "heartbeat"
                        Report(Await client.HeartbeatAsync())
                    Case "variables"
                        Dim runs As Integer
                        Integer.TryParse(Await client.GetVariableAsync("demo_runs"), runs)
                        If runs < 0 OrElse runs = Integer.MaxValue Then runs = 0
                        Await client.SetVariableAsync("demo_runs", (runs + 1).ToString())
                        Console.WriteLine("demo_runs updated. Variable count   " & (Await client.GetVariablesAsync()).Count)
                    Case "add-ons"
                        Dim items = Await client.GetAddonsAsync()
                        Console.WriteLine("Active add-ons   " & items.Count)
                        For Each item In items
                            Console.WriteLine(item.Name & "   /   " & item.Code)
                        Next
                    Case "unlock"
                        If Confirm("Redeem an add-on key?") Then Console.WriteLine((Await client.RedeemAddonAsync(Read("Add-on key", True))).Name)
                    Case "file"
                        Dim data = Await client.GetResourceAsync(Read("Resource name"))
                        Dim path = Read("New local path (blank to cancel)")
                        If path.Length = 0 OrElse Not client.IsSignedIn Then Return
                        Using stream As New FileStream(path, FileMode.CreateNew, FileAccess.Write)
                            Await stream.WriteAsync(data, 0, data.Length)
                        End Using
                        Console.WriteLine("Verified file saved.")
                    Case "logout"
                        Report(Await client.LogoutAsync())
                    Case Else
                        Help()
                End Select
        End Select
    End Function
End Module
