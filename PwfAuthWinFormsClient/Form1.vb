Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Net.Http
Imports System.Text.Json
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PWFAuth

' ═══════════════════════════════════════════════════════════════════════════
'  PWF Auth — VB.NET Windows Forms example (API Explorer) — code-behind
'
'  Built on the official PWFAuth NuGet package. The UI lives in Form1.Designer.vb
'  (editable in the Visual Studio Windows Forms Designer); this file wires each
'  button to one PwfClient call and writes the outcome to the Activity log.
'
'  Features:
'    • Activation : check key, login, heartbeat (StartHeartbeat + SessionEnded), logout
'    • Trial/Reset: free trial, move a license to this PC (ResetHardwareIdAsync)
'    • Accounts   : register (with or without a key), login, redeem a key, change password
'    • App info   : name / version / download URL, update check
'    • Variables  : save, read, delete and list user variables (Get/SetVariableAsync)
'
'  https://pwfauth.com   ·   API reference: https://pwfauth.com/api-reference
' ═══════════════════════════════════════════════════════════════════════════
Partial Public Class Form1

    ' ── Configuration ──────────────────────────────────────────────────────
    Private Const DefaultBaseUrl As String = "https://pwfauth.com"
    ' The version of THIS app, sent by "Check for an update".
    Private Const AppVersion As String = "2.2.0"

    ' ── Status colors (semantic — used by the handlers, not the layout) ─────
    Private Shared ReadOnly TextC As Color = Color.FromArgb(237, 237, 237)
    Private Shared ReadOnly GreenC As Color = Color.FromArgb(60, 207, 145)
    Private Shared ReadOnly RedC As Color = Color.FromArgb(255, 150, 150)
    Private Shared ReadOnly MutedC As Color = Color.FromArgb(184, 184, 184)

    ' ── One client for the whole app ────────────────────────────────────────
    ' PwfClient holds the session (SessionId, LicenseKey) and runs the heartbeat,
    ' so keep one instance until the app secret changes or the session ends.
    Private _client As PwfClient
    Private _clientSecret As String = ""

    Public Sub New()
        InitializeComponent()          ' from Form1.Designer.vb
        InitRuntime()
        ActiveControl = txtKey         ' start in the License key box
    End Sub

    Private Sub InitRuntime()
        BackColor = Color.FromArgb(10, 10, 10)
        lblSubtitle.Text = "VB.NET  2.2.0     /     PWFAuth  1.11.1     /     Signed replies V2"
        lblResetNote.Text = "Moving a license disconnects every linked device. The app’s cooldown applies."
        txtSecret.Text = If(Environment.GetEnvironmentVariable("PWFAUTH_SECRET"), "").Trim()
        Environment.SetEnvironmentVariable("PWFAUTH_SECRET", Nothing)
        txtSecret.PlaceholderText = "Enter the 64-character app secret for this run"
        txtBaseUrl.Text = DefaultBaseUrl
        txtBaseUrl.ReadOnly = True
        For Each box In {txtKey, txtAccKey, txtResetKey, txtAccPass, txtNewPass, txtCurPass}
            box.UseSystemPasswordChar = True
        Next
        BuildPortal()
        LogLine("Ready. Use a test app and a test customer.")
    End Sub

    ' ── Convenience: select-all when the key box gains focus ────────────────
    Private Sub txtKey_Enter(sender As Object, e As EventArgs) Handles txtKey.Enter
        txtKey.SelectAll()
    End Sub

    ' ═════════════════════════════════════════════════════════════════════════
    '  Activation
    ' ═════════════════════════════════════════════════════════════════════════

    ' CHECK KEY — read-only status; no session, no device seat used.
    Private Async Sub OnCheckClick(sender As Object, e As EventArgs) Handles btnCheck.Click
        Dim key = txtKey.Text.Trim()
        If key = "" Then LogLine("!  Enter a license key first.") : Return
        Await RunAsync(sender, "check-key",
            Async Function()
                Dim r = Await GetClient().CheckKeyAsync(key)
                If r.Success AndAlso r.GetBoolean("valid", False) Then
                    Dim extra = ""
                    If Str(r, "key", "days_remaining") <> "" Then extra = " · " & Str(r, "key", "days_remaining") & " days left"
                    Dim features = EnabledFeatures(r)
                    If features <> "" Then extra &= " · features: " & features
                    LogLine("[OK] check-key: valid — status " & Str(r, "key", "status") & ", expires " &
                            NotEmpty(Str(r, "key", "expires_at"), "at first login + duration") & extra)
                ElseIf r.Success Then
                    LogLine("[--] check-key: not valid — status " & Str(r, "key", "status"))
                Else
                    LogLine("[--] check-key: " & Reason(r))
                End If
            End Function)
    End Sub

    ' LOGIN — binds the key to this PC and opens a session, then starts the
    ' heartbeat. StartHeartbeat is called here, on the UI thread, so SessionEnded
    ' is raised on the UI thread too and may touch controls directly.
    Private Async Sub OnLoginClick(sender As Object, e As EventArgs) Handles btnLogin.Click
        Dim key = txtKey.Text.Trim()
        If key = "" Then LogLine("!  Enter a license key first.") : Return
        Await RunAsync(sender, "login",
            Async Function()
                Dim client = GetClient()
                If client.IsSignedIn Then LogLine("Sign out before switching users.") : Return
                Dim r = Await client.LoginAsync(key)
                If r.Success Then
                    SessionStarted(client, r, "License")
                Else
                    lblSession.ForeColor = RedC
                    lblSession.Text = "Login refused: " & Reason(r)
                    LogLine("[--] login: " & Reason(r))
                    If r.ErrorCode = PwfErrorCodes.HwidMismatch OrElse r.ErrorCode = PwfErrorCodes.DeviceLimit Then
                        ' Bound to another PC: the customer can move it here themselves.
                        txtResetKey.Text = key
                        LogLine("   This key is bound to another computer — Trial & Reset → ""Move license to this PC"".")
                    End If
                End If
            End Function)
    End Sub

    ' ONE HEARTBEAT by hand. The background heartbeat started at login already
    ' does this every few seconds; this button just shows a single call.
    Private Async Sub OnHeartbeatClick(sender As Object, e As EventArgs) Handles btnHeartbeat.Click
        If _client Is Nothing OrElse Not _client.IsSignedIn Then LogLine("!  Login first — no active session.") : Return
        Await RunAsync(sender, "heartbeat",
            Async Function()
                Dim r = Await _client.HeartbeatAsync()
                If r.Success Then LogLine("[OK] heartbeat: session alive") Else LogLine("[--] heartbeat: " & Reason(r))
            End Function)
    End Sub

    ' LOGOUT — stops the heartbeat and ends the session. The key stays bound here.
    Private Async Sub OnLogoutClick(sender As Object, e As EventArgs) Handles btnLogout.Click
        If _client Is Nothing OrElse Not _client.IsSignedIn Then LogLine("!  No active session to log out.") : Return
        Await RunAsync(sender, "logout",
            Async Function()
                Try
                    Dim r = Await _client.LogoutAsync()
                    If r IsNot Nothing AndAlso r.Success Then LogLine("[OK] logout: session closed") Else LogLine("[--] logout: " & Reason(r))
                Finally
                    ShowNoSession()
                End Try
            End Function)
    End Sub

    ' The heartbeat ended the session: banned, paused, expired, reset, revoked,
    ' maintenance, a password change — or the server could not be reached for
    ' several beats in a row. Raised on the UI thread (see OnLoginClick).
    Private Sub Client_SessionEnded(sender As Object, e As SessionEndedEventArgs)
        If sender IsNot _client OrElse IsDisposed Then Return
        ClearAccess()
        lblSession.ForeColor = RedC
        lblSession.Text = "Session ended: " & DescribeCode(e.ErrorCode)
        LogLine(lblSession.Text)
    End Sub

    ' ═════════════════════════════════════════════════════════════════════════
    '  Trial & Reset
    ' ═════════════════════════════════════════════════════════════════════════

    ' FREE TRIAL — a trial key bound to this PC (if the app allows trials).
    Private Async Sub OnTrialClick(sender As Object, e As EventArgs) Handles btnTrial.Click
        If _client IsNot Nothing AndAlso _client.IsSignedIn Then LogLine("Sign out before starting a trial.") : Return
        Await RunAsync(sender, "trial",
            Async Function()
                Dim r = Await GetClient().CreateTrialAsync()
                If r.Success Then
                    LogLine("[OK] trial: key entered on Activation (expires " & Str(r, "expires_at") & ")")
                    txtKey.Text = Str(r, "trial_key")
                    tabs.SelectedTab = tabActivation
                Else
                    LogLine("[--] trial: " & Reason(r))
                End If
            End Function)
    End Sub

    ' MOVE A LICENSE TO THIS PC — unbinds the key from every computer it is bound
    ' to, so the next login binds it here. The app's cooldown applies (12 h by
    ' default), so a real app asks the customer first.
    Private Async Sub OnResetClick(sender As Object, e As EventArgs) Handles btnReset.Click
        If _client IsNot Nothing AndAlso _client.IsSignedIn Then LogLine("Sign out before moving a license.") : Return
        Dim key = txtResetKey.Text.Trim()
        If key = "" Then LogLine("!  Enter the license key to move.") : Return
        If MessageBox.Show(Me, "Move this license here?" & Environment.NewLine &
                           "This unlinks every device on the key. A cooldown may apply.",
                           "Move license", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return
        Await RunAsync(sender, "move-license",
            Async Function()
                Dim r = Await GetClient().ResetHardwareIdAsync(key, txtResetReason.Text.Trim())
                If r.Success Then
                    LogLine("[OK] move-license: " & Reason(r) & " Next move allowed: " & NotEmpty(Str(r, "next_reset_at"), "any time"))
                    txtKey.Text = key
                    txtResetKey.Clear()
                    tabs.SelectedTab = tabActivation
                Else
                    LogLine("[--] move-license: " & Reason(r))
                End If
            End Function)
    End Sub

    ' ═════════════════════════════════════════════════════════════════════════
    '  Accounts
    ' ═════════════════════════════════════════════════════════════════════════

    ' REGISTER — create an end-user account (username / password).
    Private Async Sub OnRegisterClick(sender As Object, e As EventArgs) Handles btnRegister.Click
        If txtAccUser.Text.Trim() = "" OrElse txtAccPass.Text = "" Then LogLine("Enter your username and password.") : Return
        Await RunAsync(sender, "register",
            Async Function()
                Dim r = Await GetClient().RegisterAccountAsync(txtAccUser.Text.Trim(), txtAccPass.Text, txtAccEmail.Text.Trim())
                If r.Success Then
                    LogLine("[OK] register: account created")
                ElseIf r.ErrorCode = PwfErrorCodes.KeyRequired Then
                    LogLine("[--] register: " & Reason(r) & " — enter an unused key and use ""Register with the key"".")
                Else
                    LogLine("[--] register: " & Reason(r))
                End If
            End Function)
    End Sub

    ' REGISTER WITH A KEY — the account takes the key's time and device limit,
    ' and the key is used up. Needed when the app turned on "Sign-up needs a
    ' license key" in App Settings.
    Private Async Sub OnRegisterKeyClick(sender As Object, e As EventArgs) Handles btnRegisterKey.Click
        If txtAccKey.Text.Trim() = "" Then LogLine("!  Enter an unused license key first.") : Return
        If txtAccUser.Text.Trim() = "" OrElse txtAccPass.Text = "" Then LogLine("Enter your username and password.") : Return
        Await RunAsync(sender, "register-with-key",
            Async Function()
                Dim r = Await GetClient().RegisterAccountWithKeyAsync(txtAccUser.Text.Trim(), txtAccPass.Text, txtAccKey.Text.Trim(), txtAccEmail.Text.Trim())
                If r.Success Then
                    LogLine("[OK] register-with-key: account created, expires " &
                            NotEmpty(Str(r, "user", "expires_at"), "never"))
                Else
                    LogLine("[--] register-with-key: " & Reason(r))
                End If
            End Function)
    End Sub

    ' ACCOUNT LOGIN — signs the account in on this PC and starts the heartbeat,
    ' exactly like a license login.
    Private Async Sub OnAccLoginClick(sender As Object, e As EventArgs) Handles btnAccLogin.Click
        If txtAccUser.Text.Trim() = "" Then LogLine("!  Enter (or register) a username first.") : Return
        If txtAccPass.Text = "" Then LogLine("Enter your password.") : Return
        Await RunAsync(sender, "account-login",
            Async Function()
                Dim client = GetClient()
                If client.IsSignedIn Then LogLine("Sign out before switching users.") : Return
                Dim r = Await client.AccountLoginAsync(txtAccUser.Text.Trim(), txtAccPass.Text)
                If r.Success Then
                    SessionStarted(client, r, "Account")
                Else
                    LogLine("[--] account-login: " & Reason(r))
                End If
            End Function)
    End Sub

    ' REDEEM A KEY — adds an unused key's time to the account and uses the key up.
    ' Works with the username and password, even while the account has expired.
    Private Async Sub OnRedeemClick(sender As Object, e As EventArgs) Handles btnRedeem.Click
        If txtAccUser.Text.Trim() = "" Then LogLine("!  Enter the account username first.") : Return
        If txtAccKey.Text.Trim() = "" Then LogLine("!  Enter an unused license key first.") : Return
        If txtAccPass.Text = "" Then LogLine("Enter your password.") : Return
        Await RunAsync(sender, "redeem",
            Async Function()
                Dim r = Await GetClient().RedeemKeyAsync(txtAccUser.Text.Trim(), txtAccPass.Text, txtAccKey.Text.Trim())
                If r.Success Then
                    LogLine("[OK] redeem: +" & NotEmpty(Str(r, "days_added"), "0") & " days, expires " & NotEmpty(Str(r, "expires_at"), "never"))
                Else
                    LogLine("[--] redeem: " & Reason(r))
                End If
            End Function)
    End Sub

    ' CHANGE PASSWORD — also signs the account out on every device: a running
    ' heartbeat for it reports that through SessionEnded within one beat.
    Private Async Sub OnChangePassClick(sender As Object, e As EventArgs) Handles btnChangePass.Click
        If txtAccUser.Text.Trim() = "" Then LogLine("!  Enter the account username first.") : Return
        If txtCurPass.Text = "" OrElse txtNewPass.Text = "" Then LogLine("Enter both passwords.") : Return
        Await RunAsync(sender, "change-password",
            Async Function()
                Dim r = Await GetClient().ChangeAccountPasswordAsync(txtAccUser.Text.Trim(), txtCurPass.Text, txtNewPass.Text)
                If r.Success Then
                    LogLine("[OK] change-password: password updated — every session of the account was signed out")
                    Try
                        If _client.IsSignedIn Then Await _client.LogoutAsync()
                    Finally
                        ShowNoSession()
                    End Try
                Else
                    LogLine("[--] change-password: " & Reason(r))
                End If
            End Function)
    End Sub

    ' ═════════════════════════════════════════════════════════════════════════
    '  App info
    ' ═════════════════════════════════════════════════════════════════════════

    ' APP INFO — public branding + version + download URL. Encrypted reply.
    Private Async Sub OnAppInfoClick(sender As Object, e As EventArgs) Handles btnAppInfo.Click
        Await RunAsync(sender, "app-info",
            Async Function()
                Dim r = Await GetClient().GetAppInfoAsync()
                If r.Success Then
                    lblAppInfo.ForeColor = TextC
                    lblAppInfo.Text = "Name:       " & Str(r, "app", "name") & Environment.NewLine &
                                      "Version:    " & Str(r, "app", "version") & Environment.NewLine &
                                      "Download:   " & NotEmpty(Str(r, "app", "download_url"), "—") & Environment.NewLine &
                                      "Message:    " & NotEmpty(Str(r, "app", "login_message"), "—") & Environment.NewLine &
                                      "Maintenance: " & If(Str(r, "app", "maintenance_mode") = "true", "ON — " & Str(r, "app", "maintenance_msg"), "off")
                    LogLine("[OK] app-info: " & Str(r, "app", "name") & " v" & Str(r, "app", "version"))
                Else
                    lblAppInfo.ForeColor = RedC
                    lblAppInfo.Text = "Failed: " & Reason(r)
                    LogLine("[--] app-info: " & Reason(r))
                End If
            End Function)
    End Sub

    ' UPDATE CHECK — is there a build newer than this app's version?
    Private Async Sub OnUpdateClick(sender As Object, e As EventArgs) Handles btnUpdate.Click
        Await RunAsync(sender, "update-check",
            Async Function()
                Dim r = Await GetClient().CheckUpdateAsync(AppVersion)
                If Not r.Success Then
                    LogLine("[--] update-check: " & Reason(r))
                ElseIf r.GetBoolean("update_available", False) Then
                    LogLine("[OK] update-check: v" & Str(r, "update", "version") & " is available (this app is v" & AppVersion & ")")
                Else
                    LogLine("[OK] update-check: v" & AppVersion & " is the latest version")
                End If
            End Function)
    End Sub

    ' ═════════════════════════════════════════════════════════════════════════
    '  User variables
    ' ═════════════════════════════════════════════════════════════════════════

    ' USER VARIABLES — small values kept on the server for the
    ' signed-in key or account: settings, progress, flags. They follow the customer
    ' to another PC, and you see and edit them in your panel (Licences or Users →
    ' the side panel → Variables). A refusal (no session, a bad name, the limit of
    ' 50 a customer, 4 KB a value) throws PwfRefusedException with the server's code.

    Private Async Sub OnVarSetClick(sender As Object, e As EventArgs) Handles btnVarSet.Click
        Dim name = txtVarName.Text.Trim()
        If Not VarsReady(name) Then Return
        Dim value = txtVarValue.Text
        Await RunVarsAsync(sender, "set-variable",
            Async Function()
                Await _client.SetVariableAsync(name, value)
                If Not _client.IsSignedIn Then Return
                ShowVars("Saved  " & name & " = " & value, GreenC)
                LogLine("[OK] set-variable: " & name)
            End Function)
    End Sub

    Private Async Sub OnVarGetClick(sender As Object, e As EventArgs) Handles btnVarGet.Click
        Dim name = txtVarName.Text.Trim()
        If Not VarsReady(name) Then Return
        Await RunVarsAsync(sender, "get-variable",
            Async Function()
                Dim value = Await _client.GetVariableAsync(name)
                If Not _client.IsSignedIn Then Return    ' Nothing when never set
                If value Is Nothing Then
                    ShowVars(name & " is not set for this customer.", MutedC)
                    LogLine("[OK] get-variable: " & name & " is not set")
                Else
                    txtVarValue.Text = value
                    ShowVars(name & " = " & value, TextC)
                    LogLine("[OK] variable retrieved")
                End If
            End Function)
    End Sub

    Private Async Sub OnVarDeleteClick(sender As Object, e As EventArgs) Handles btnVarDelete.Click
        Dim name = txtVarName.Text.Trim()
        If Not VarsReady(name) Then Return
        Await RunVarsAsync(sender, "delete-variable",
            Async Function()
                Dim had = Await _client.DeleteVariableAsync(name)
                ShowVars(If(had, "Deleted " & name & ".", name & " was not set."), If(had, GreenC, MutedC))
                LogLine("[OK] delete-variable: " & name & If(had, " deleted", " was not set"))
            End Function)
    End Sub

    Private Async Sub OnVarListClick(sender As Object, e As EventArgs) Handles btnVarList.Click
        If Not VarsReady(Nothing) Then Return
        Await RunVarsAsync(sender, "list-variables",
            Async Function()
                Dim all = Await _client.GetVariablesAsync()
                If Not _client.IsSignedIn Then Return
                Dim lines As New List(Of String)
                For Each variable In all
                    lines.Add(variable.Key & " = " & variable.Value)
                Next
                ShowVars(If(lines.Count = 0, "No variables yet for this customer.", String.Join(Environment.NewLine, lines)), TextC)
                LogLine("[OK] list-variables: " & all.Count & If(all.Count = 1, " variable", " variables"))
            End Function)
    End Sub

    ' A session is needed, and a name for everything but "List all".
    Private Function VarsReady(name As String) As Boolean
        If _client Is Nothing OrElse Not _client.IsSignedIn Then
            ShowVars("Login first: variables belong to the signed-in key or account.", RedC)
            LogLine("!  Login first — no active session.")
            Return False
        End If
        If name IsNot Nothing AndAlso name = "" Then
            ShowVars("Enter a name: letters, digits, _ . or - (up to 64).", RedC)
            Return False
        End If
        Return True
    End Function

    ' RunAsync, plus the server's refusal shown on the tab.
    Private Async Function RunVarsAsync(sender As Object, name As String, work As Func(Of Task)) As Task
        Await RunAsync(sender, name,
            Async Function()
                Try
                    Await work()
                Catch ex As PwfRefusedException
                    ShowVars("Refused: " & DescribeCode(ex.ErrorCode), RedC)
                    Throw
                End Try
            End Function)
    End Function

    Private Sub ShowVars(text As String, color As Color)
        lblVars.ForeColor = color
        lblVars.Text = text
    End Sub

    ' ═════════════════════════════════════════════════════════════════════════
    '  Helpers
    ' ═════════════════════════════════════════════════════════════════════════

    ' The endpoint is fixed. Reuse the client while the app secret is unchanged.
    Private Function GetClient() As PwfClient
        Dim secret = txtSecret.Text.Trim()
        If _client IsNot Nothing AndAlso secret = _clientSecret Then Return _client

        If _client IsNot Nothing Then
            RemoveHandler _client.SessionEnded, AddressOf Client_SessionEnded
            RemoveHandler _client.AddonsChanged, AddressOf AccessChanged
            _client.Dispose()          ' stops its heartbeat; the server ends the session on timeout
            _client = Nothing
            LogLine("Settings changed — started a new client.")
        End If
        Dim created As New PwfClient(New PwfClientOptions With {.AppSecret = secret, .BaseUrl = DefaultBaseUrl})
        AddHandler created.SessionEnded, AddressOf Client_SessionEnded
        AddHandler created.AddonsChanged, AddressOf AccessChanged
        _client = created
        _clientSecret = secret
        Return created
    End Function

    Private busy As Boolean
    Private exitPending As Boolean

    Private Async Function RunAsync(sender As Object, name As String, work As Func(Of Task)) As Task
        If busy Then Return
        If Not System.Text.RegularExpressions.Regex.IsMatch(txtSecret.Text.Trim(), "\A[0-9a-fA-F]{64}\z") Then
            LogLine("Enter the 64 hexadecimal characters from App settings.")
            Return
        End If
        busy = True
        tabs.Enabled = False
        txtSecret.ReadOnly = True
        Try
            Await work()
        Catch ex As PwfRefusedException
            LogLine(name & ": " & DescribeCode(ex.ErrorCode))
            If (PwfErrorCodes.EndsSession(ex.ErrorCode) OrElse ex.ErrorCode = "CLIENT_TOO_OLD") AndAlso _client IsNot Nothing Then
                _client.Dispose()
                _client = Nothing
                ShowNoSession()
            End If
        Catch ex As PwfSecurityException
            LogLine("The reply or file could not be verified. Operation stopped.")
        Catch ex As PwfHardwareIdException
            LogLine("No stable device ID is available on this PC.")
        Catch ex As PwfCryptoException
            LogLine("Could not verify the encrypted reply. Check your app secret.")
        Catch ex As PwfHttpException When ex.StatusCode = 401
            LogLine("App secret refused. Check App settings.")
        Catch ex As IO.IOException
            LogLine("Could not save the file. Check disk space and permissions.")
        Catch ex As Exception
            LogLine(name & " failed. Check the connection, app settings and file permissions.")
        Finally
            busy = False
            tabs.Enabled = True
            txtSecret.ReadOnly = _client IsNot Nothing AndAlso _client.IsSignedIn
            If exitPending Then BeginInvoke(New Action(AddressOf Close))
        End Try
    End Function

    Private Sub ShowNoSession()
        ClearAccess()
        lblSession.ForeColor = MutedC
        lblSession.Text = "Signed out. Check a key or sign in to start a session."
    End Sub

    ' A value from the reply, following nested objects: Str(r, "app", "name").
    Private Shared Function Str(r As PwfResponse, ParamArray path As String()) As String
        If r Is Nothing Then Return ""
        Dim el As JsonElement = r.Root
        For Each part As String In path
            Dim child As JsonElement
            If el.ValueKind <> JsonValueKind.Object OrElse Not el.TryGetProperty(part, child) Then Return ""
            el = child
        Next
        Select Case el.ValueKind
            Case JsonValueKind.String : Return el.GetString()
            Case JsonValueKind.Number, JsonValueKind.True, JsonValueKind.False : Return el.GetRawText()
            Case Else : Return ""
        End Select
    End Function

    ' The feature flags that are ON, e.g. "pro, export".
    Private Shared Function EnabledFeatures(r As PwfResponse) As String
        Dim names As New List(Of String)
        Dim fe As JsonElement
        If r.TryGetProperty("features", fe) AndAlso fe.ValueKind = JsonValueKind.Object Then
            For Each p In fe.EnumerateObject()
                If p.Value.ValueKind = JsonValueKind.True Then names.Add(p.Name)
            Next
        End If
        Return String.Join(", ", names)
    End Function

    Private Shared Function NotEmpty(value As String, fallback As String) As String
        Return If(String.IsNullOrEmpty(value), fallback, value)
    End Function

    ' Keep raw messages out of the activity log.
    Private Shared Function Reason(r As PwfResponse) As String
        If r Is Nothing Then Return "no reply"
        If r.Success Then Return "Completed"
        Return DescribeCode(r.ErrorCode)
    End Function

    Private Sub LogLine(msg As String)
        txtLog.AppendText("[" & DateTime.Now.ToString("HH:mm:ss") & "] " & msg & Environment.NewLine)
    End Sub

    ' Closing the window: end the session now instead of letting the server time
    ' it out. Task.Run keeps the wait off the UI thread's context.
    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If busy Then
            exitPending = True
            e.Cancel = True
            Return
        End If
        MyBase.OnFormClosing(e)
        If _client IsNot Nothing Then
            Dim client = _client
            _client = Nothing
            RemoveHandler client.SessionEnded, AddressOf Client_SessionEnded
            RemoveHandler client.AddonsChanged, AddressOf AccessChanged
            Try
                If client.IsSignedIn Then Task.Run(Function() client.LogoutAsync()).Wait(TimeSpan.FromSeconds(3))
            Catch ex As AggregateException
                ' Offline: the server ends the session on its own timeout.
            End Try
            client.Dispose()
        End If
    End Sub
End Class
