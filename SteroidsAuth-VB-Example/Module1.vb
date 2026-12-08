Imports System
Imports System.Threading.Tasks
Imports SteroidAuthVB.SteroidAuthVB

Module Module1
    Sub Main()
        RunAsync().GetAwaiter().GetResult()
    End Sub

    Function Ask(envKey As String, label As String, Optional fallback As String = "") As String
        Dim v = Environment.GetEnvironmentVariable(envKey)
        If Not String.IsNullOrWhiteSpace(v) Then Return v.Trim()
        Console.Write(If(String.IsNullOrEmpty(fallback), label & ": ", label & " [" & fallback & "]: "))
        Dim entered = Console.ReadLine()
        If entered Is Nothing Then Return fallback
        entered = entered.Trim()
        Return If(String.IsNullOrEmpty(entered), fallback, entered)
    End Function

    Async Function RunAsync() As Task
        Console.WriteLine("================================================")
        Console.WriteLine("  Steroid Auth — Official VB.NET Console Client ")
        Console.WriteLine("  Endpoint: https://steroidsauth.pages.dev      ")
        Console.WriteLine("================================================")

        Dim baseUrl = Ask("STEROID_API_URL", "API Base URL", "https://steroidsauth.pages.dev")
        Dim appName = Ask("STEROID_APP_NAME", "App Name (leave blank for Public App ID)")

        Using auth As SteroidAuthClient = If(
            Not String.IsNullOrWhiteSpace(appName),
            New SteroidAuthClient(appName, Ask("STEROID_OWNER_ID", "Owner ID"), Ask("STEROID_APP_SECRET", "App Secret"), "1.0.0", baseUrl),
            New SteroidAuthClient(Ask("STEROID_APP_ID", "Public Application ID (app_...)"), "1.0.0", baseUrl)
        )
            Console.WriteLine("Connecting (HWID: " & auth.Hwid & ")...")
            Console.WriteLine("Init -> " & Await auth.InitializeAsync())

            While True
                Console.WriteLine(vbCrLf & "[1] Login | [2] Register | [3] License Only | [4] Session & Sub | [5] Logout & Exit")
                Dim choice = Console.ReadLine()
                If choice Is Nothing Then Exit While
                choice = choice.Trim()

                If choice = "1" Then
                    Console.WriteLine("Login -> " & Await auth.LoginAsync(Ask("STEROID_USERNAME", "Username"), Ask("STEROID_PASSWORD", "Password")))
                ElseIf choice = "2" Then
                    Console.WriteLine("Register -> " & Await auth.RegisterAsync(Ask("STEROID_USERNAME", "Username"), Ask("STEROID_PASSWORD", "Password"), Ask("STEROID_EMAIL", "Email (optional)"), Ask("STEROID_LICENSE_KEY", "License (optional)")))
                ElseIf choice = "3" Then
                    Console.WriteLine("License -> " & Await auth.ActivateLicenseAsync(Ask("STEROID_LICENSE_KEY", "License Key")))
                ElseIf choice = "4" Then
                    Console.WriteLine("Session -> " & Await auth.CheckSessionAsync())
                ElseIf choice = "5" OrElse choice = "0" Then
                    Await auth.LogoutAsync()
                    Console.WriteLine("Signed out.")
                    Exit While
                End If
            End While
        End Using
    End Function
End Module
