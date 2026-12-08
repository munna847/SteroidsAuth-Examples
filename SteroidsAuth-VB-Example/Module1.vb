Imports System
Imports System.Threading.Tasks
Imports SteroidAuthVB.SteroidAuthVB

Module Module1
    Sub Main()
        RunAsync().GetAwaiter().GetResult()
    End Sub

    Async Function RunAsync() As Task
        Console.WriteLine("=== Steroid Auth — Official VB.NET Example (https://steroidsauth.pages.dev) ===")
        Console.Write("Public Application ID (app_...): ")
        Dim appId = Console.ReadLine().Trim()

        Using auth As New SteroidAuthClient(appId, "1.0.0", "https://steroidsauth.pages.dev")
            Console.WriteLine("Init -> " & Await auth.InitializeAsync())
            Console.WriteLine("1. Login | 2. Register | 3. License Key Only")
            Dim choice = Console.ReadLine().Trim()

            If choice = "1" Then
                Console.Write("Username: ") : Dim u = Console.ReadLine().Trim()
                Console.Write("Password: ") : Dim p = Console.ReadLine().Trim()
                Console.WriteLine("Login -> " & Await auth.LoginAsync(u, p))
            ElseIf choice = "2" Then
                Console.Write("Username: ") : Dim u = Console.ReadLine().Trim()
                Console.Write("Password: ") : Dim p = Console.ReadLine().Trim()
                Console.Write("License Key (optional): ") : Dim k = Console.ReadLine().Trim()
                Console.WriteLine("Register -> " & Await auth.RegisterAsync(u, p, "", k))
            Else
                Console.Write("License Key: ") : Dim k = Console.ReadLine().Trim()
                Console.WriteLine("License -> " & Await auth.ActivateLicenseAsync(k))
            End If

            Console.WriteLine("Session -> " & Await auth.CheckSessionAsync())
            Await auth.LogoutAsync()
        End Using
    End Function
End Module
