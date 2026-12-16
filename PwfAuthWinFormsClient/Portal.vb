Imports System.Diagnostics
Imports System.IO
Imports System.Text.RegularExpressions
Imports PWFAuth

Friend Class ExplorerTabs
    Inherits TabControl

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        SizeMode = TabSizeMode.Fixed
        ItemSize = New Size(105, 32)
    End Sub

    Protected Overrides Sub OnSelectedIndexChanged(e As EventArgs)
        MyBase.OnSelectedIndexChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        g.Clear(Color.FromArgb(20, 20, 20))
        For i = 0 To TabCount - 1
            Dim bounds = GetTabRect(i)
            Dim selected = i = SelectedIndex
            Dim ink = If(selected, Color.FromArgb(60, 207, 145), Color.FromArgb(237, 237, 237))
            If selected Then
                Using brush As New SolidBrush(ink)
                    g.FillRectangle(brush, bounds.Left + 6, bounds.Bottom - 3, bounds.Width - 12, 2)
                End Using
                If Focused Then ControlPaint.DrawFocusRectangle(g, bounds)
            End If
            TextRenderer.DrawText(g, TabPages(i).Text, Font, bounds, ink,
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
        Next
    End Sub
End Class

Partial Public Class Form1
    Private ReadOnly accessList As New ListBox()
    Private ReadOnly addKey As New TextBox With {.UseSystemPasswordChar = True, .PlaceholderText = "Add-on key"}
    Private ReadOnly fileInput As New TextBox With {.PlaceholderText = "File name from App settings → Files"}
    Private ReadOnly copyId As New Button With {.Text = "Copy Support ID", .Enabled = False}
    Private ReadOnly portal As New Button With {.Text = "Customer portal ↗"}
    Private ReadOnly surface As Color = Color.FromArgb(20, 20, 20)
    Private ReadOnly field As Color = Color.FromArgb(38, 38, 38)

    Private Sub BuildPortal()
        Dim content As New TabPage("Add-ons / files")
        tabs.TabPages.Add(content)
        copyId.SetBounds(366, 13, 135, 32)
        portal.SetBounds(506, 13, 155, 32)
        Controls.AddRange({copyId, portal})
        AddHandler portal.Click, Sub()
            Try
                Process.Start(New ProcessStartInfo("https://pwfauth.com/customer") With {.UseShellExecute = True})
            Catch
                LogLine("Open https://pwfauth.com/customer in your browser.")
            End Try
        End Sub
        AddHandler copyId.Click, Sub()
            If _client Is Nothing OrElse Not _client.IsSignedIn OrElse Support(_client.SupportId) = "" Then Return
            Try
                Clipboard.SetText(_client.SupportId)
                LogLine("Copied Support ID.")
            Catch
                LogLine("Clipboard busy. Try again.")
            End Try
        End Sub
        Dim refreshButton As New Button With {.Text = "Refresh"}
        Dim redeem As New Button With {.Text = "Redeem add-on"}
        Dim save As New Button With {.Text = "Download…"}
        Dim help As New Label With {.Text = "Protected file   /   The SDK verifies the file before you choose a destination."}
        Dim head As New Label With {.Text = "Active add-ons   /   Updated by the session heartbeat."}
        head.SetBounds(18, 19, 430, 24)
        refreshButton.SetBounds(468, 11, 150, 31)
        accessList.SetBounds(18, 51, 600, 101)
        accessList.HorizontalScrollbar = True
        accessList.BorderStyle = BorderStyle.None
        addKey.SetBounds(18, 160, 436, 28)
        redeem.SetBounds(468, 156, 150, 33)
        help.SetBounds(18, 215, 595, 22)
        fileInput.SetBounds(18, 248, 436, 28)
        save.SetBounds(468, 243, 150, 33)
        content.Controls.AddRange({head, refreshButton, accessList, addKey, redeem, help, fileInput, save})
        AddHandler refreshButton.Click, Async Sub(s, e)
            If Not SignedIn() Then Return
            Await RunAsync(s, "add-ons", Async Function()
                Await _client.GetAddonsAsync()
                ShowAccess()
            End Function)
        End Sub
        AddHandler redeem.Click, Async Sub(s, e)
            If Not SignedIn() Then Return
            Dim key = addKey.Text.Trim()
            If key = "" Then LogLine("Enter an add-on key.") : Return
            addKey.Clear()
            Await RunAsync(s, "redeem add-on", Async Function()
                Await _client.RedeemAddonAsync(key)
                ShowAccess()
                If _client.IsSignedIn Then LogLine("Add-on redeemed.")
            End Function)
        End Sub
        AddHandler save.Click, Async Sub(s, e)
            If Not SignedIn() Then Return
            Dim resource = fileInput.Text.Trim()
            If resource = "" Then LogLine("Enter a protected file name.") : Return
            Await RunAsync(s, "protected file", Async Function()
                Dim owner = _client
                Dim data = Await owner.GetResourceAsync(resource)
                If Not owner.IsSignedIn OrElse owner IsNot _client Then Return
                Using dlg As New SaveFileDialog With {.FileName = "resource.bin", .OverwritePrompt = True}
                    If dlg.ShowDialog(Me) <> DialogResult.OK OrElse Not owner.IsSignedIn OrElse owner IsNot _client Then Return
                    Await File.WriteAllBytesAsync(dlg.FileName, data)
                    LogLine($"Saved {data.Length:N0} verified bytes.")
                End Using
            End Function)
        End Sub
        StyleChildren(Me)
        ShowAccess()
    End Sub

    Private Sub StyleChildren(parent As Control)
        For Each part As Control In parent.Controls
            part.ForeColor = TextC
            If TypeOf part Is Button Then
                Dim b = DirectCast(part, Button)
                b.UseVisualStyleBackColor = False
                b.FlatStyle = FlatStyle.Flat
                b.FlatAppearance.BorderSize = 0
                b.BackColor = field
                If b Is btnLogin OrElse b Is btnAccLogin Then
                    b.BackColor = TextC
                    b.ForeColor = BackColor
                End If
            ElseIf TypeOf part Is TextBox OrElse TypeOf part Is ListBox Then
                part.BackColor = field
                If TypeOf part Is TextBox Then DirectCast(part, TextBox).BorderStyle = BorderStyle.FixedSingle
            ElseIf TypeOf part Is TabPage Then
                DirectCast(part, TabPage).UseVisualStyleBackColor = False
                part.BackColor = surface
            ElseIf TypeOf part Is Label Then
                part.BackColor = parent.BackColor
                If part IsNot lblTitle Then part.ForeColor = MutedC
            End If
            StyleChildren(part)
        Next
    End Sub

    Private Function SignedIn() As Boolean
        If _client IsNot Nothing AndAlso _client.IsSignedIn Then Return True
        LogLine("Sign in with a license or account first.")
        Return False
    End Function

    Private Shared Function Support(id As String) As String
        Return If(Regex.IsMatch(If(id, ""), "\A[0-9]{8}\z"), id, "")
    End Function

    Private Sub ShowAccess()
        accessList.Items.Clear()
        Dim active = _client IsNot Nothing AndAlso _client.IsSignedIn
        txtSecret.ReadOnly = active
        copyId.Enabled = active AndAlso Support(_client.SupportId) <> ""
        copyId.Visible = copyId.Enabled
        lblHwid.Text = If(copyId.Enabled, "Support ID   " & _client.SupportId, "Support ID   —")
        If active Then
            For Each item In _client.Addons
                accessList.Items.Add(item.Name & "   /   " & item.Code & "   ·   " &
                    If(item.IsLifetime, "Lifetime", item.ExpiresAt?.ToLocalTime().ToString("dd MMM yyyy")))
            Next
        End If
        If accessList.Items.Count = 0 Then accessList.Items.Add(If(active, "No active add-ons", "Sign in to see your add-ons."))
    End Sub

    Private Sub AccessChanged(sender As Object, e As EventArgs)
        If sender Is _client AndAlso Not IsDisposed Then ShowAccess()
    End Sub

    Private Sub SessionStarted(client As PwfClient, reply As PwfResponse, method As String)
        If Not client.IsSignedIn Then Throw New PwfSecurityException("Incomplete session")
        client.StartHeartbeat()
        ShowAccess()
        lblSession.ForeColor = GreenC
        txtAccPass.Clear()
        txtKey.Clear()
        Dim days = Str(reply, "user", "days_remaining")
        Dim expiry = Str(reply, "user", "expires_at")
        lblSession.Text = method & "   ·   Active" & Environment.NewLine &
            If(expiry = "", If(HasLifetime(reply), "Lifetime", "Expiry unavailable"), "Expires " & expiry & If(days = "", "", "   ·   " & days & " days left")) &
            Environment.NewLine & "Heartbeat every " & client.HeartbeatIntervalSeconds & "s"
        LogLine("[OK] " & method & " signed in. Heartbeat started.")
        tabs.SelectedTab = tabActivation
    End Sub

    Private Shared Function HasLifetime(reply As PwfResponse) As Boolean
        Dim user, expiry As System.Text.Json.JsonElement
        Return reply.TryGetProperty("user", user) AndAlso user.ValueKind = System.Text.Json.JsonValueKind.Object AndAlso
            user.TryGetProperty("expires_at", expiry) AndAlso expiry.ValueKind = System.Text.Json.JsonValueKind.Null
    End Function

    Private Sub ClearAccess()
        copyId.Enabled = False
        copyId.Visible = False
        lblHwid.Text = "Support ID   —"
        txtSecret.ReadOnly = False
        accessList.Items.Clear()
        accessList.Items.Add("Sign in to see your add-ons.")
        For Each box In {txtKey, txtAccPass, txtCurPass, txtNewPass, txtAccKey, txtResetKey,
                         txtVarValue, txtVarName, txtResetReason, addKey, fileInput, txtAccEmail, txtAccUser}
            box.Clear()
        Next
        lblVars.Text = "Sign in first."
    End Sub

    Private Shared Function DescribeCode(code As String) As String
        Select Case code
            Case "CLIENT_TOO_OLD" : Return "Install the latest build before signing in."
            Case "NETWORK_LOST" : Return "Session lost. Check your connection."
            Case "CLOCK_SKEW" : Return "Check your system clock."
            Case "SELF_RESET_DISABLED" : Return "Request a device transfer in the customer portal."
            Case "RATE_LIMITED" : Return "Please wait before retrying. A cooldown may apply."
            Case "NOT_FOUND" : Return "Check the file name and your access to it."
        End Select
        Return If(Regex.IsMatch(If(code, ""), "\A[A-Z_]{2,40}\z"), code.Replace("_", " "), "Request refused")
    End Function
End Class
