Imports System
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports System.Text.Json.Serialization
Imports System.Threading.Tasks

Namespace SteroidAuthVB
    Public Class SteroidResult
        <JsonPropertyName("success")> Public Property Success As Boolean
        <JsonPropertyName("message")> Public Property Message As String = ""
        <JsonPropertyName("errorCode")> Public Property ErrorCode As String
        <JsonPropertyName("requestId")> Public Property RequestId As String = ""
    End Class

    Public Class SteroidAuthClient
        Implements IDisposable

        Private ReadOnly _http As HttpClient
        Private ReadOnly _appId As String
        Private ReadOnly _name As String
        Private ReadOnly _ownerId As String
        Private ReadOnly _secret As String
        Private ReadOnly _version As String
        Private ReadOnly _hwid As String
        Private _accessToken As String

        Public ReadOnly Property Hwid As String
            Get
                Return _hwid
            End Get
        End Property

        Public Sub New(applicationId As String, Optional version As String = "1.0.0", Optional baseUrl As String = "https://steroidsauth.pages.dev")
            _appId = applicationId.Trim()
            _name = ""
            _ownerId = ""
            _secret = ""
            _version = version.Trim()
            _hwid = "hwid_" & Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.MachineName & ":" & _appId))).Substring(0, 24).ToLowerInvariant()
            _http = New HttpClient() With {.BaseAddress = New Uri(baseUrl.TrimEnd("/"c) & "/")}
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("SteroidAuth-VBSDK/1.0")
        End Sub

        Public Sub New(name As String, ownerId As String, secret As String, Optional version As String = "1.0.0", Optional baseUrl As String = "https://steroidsauth.pages.dev")
            _appId = ""
            _name = name.Trim()
            _ownerId = ownerId.Trim()
            _secret = secret.Trim()
            _version = version.Trim()
            _hwid = "hwid_" & Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.MachineName & ":" & _name))).Substring(0, 24).ToLowerInvariant()
            _http = New HttpClient() With {.BaseAddress = New Uri(baseUrl.TrimEnd("/"c) & "/")}
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("SteroidAuth-VBSDK/1.0")
        End Sub

        Public Async Function InitializeAsync() As Task(Of String)
            Return Await PostRawAsync("api/v1/client/init", New With {.applicationId = _appId, .name = _name, .ownerId = _ownerId, .secret = _secret, .version = _version}, False)
        End Function

        Public Async Function LoginAsync(username As String, password As String) As Task(Of String)
            Dim raw = Await PostRawAsync("api/v1/client/login", New With {.applicationId = _appId, .name = _name, .ownerId = _ownerId, .secret = _secret, .username = username, .password = password, .hwid = _hwid, .installationId = _hwid, .version = _version}, False)
            CaptureToken(raw)
            Return raw
        End Function

        Public Async Function RegisterAsync(username As String, password As String, Optional email As String = "", Optional licenseKey As String = "") As Task(Of String)
            Dim raw = Await PostRawAsync("api/v1/client/register", New With {.applicationId = _appId, .name = _name, .ownerId = _ownerId, .secret = _secret, .username = username, .password = password, .email = email, .licenseKey = licenseKey, .hwid = _hwid, .installationId = _hwid, .version = _version}, False)
            CaptureToken(raw)
            Return raw
        End Function

        Public Async Function ActivateLicenseAsync(licenseKey As String) As Task(Of String)
            Dim raw = Await PostRawAsync("api/v1/client/license/activate", New With {.applicationId = _appId, .name = _name, .ownerId = _ownerId, .secret = _secret, .licenseKey = licenseKey, .hwid = _hwid, .installationId = _hwid, .version = _version}, False)
            CaptureToken(raw)
            Return raw
        End Function

        Public Async Function CheckSessionAsync() As Task(Of String)
            Return Await PostRawAsync("api/v1/client/session/check", New Object(), True)
        End Function

        Public Async Function LogoutAsync() As Task(Of String)
            Dim raw = Await PostRawAsync("api/v1/client/logout", New Object(), True)
            _accessToken = Nothing
            Return raw
        End Function

        Private Sub CaptureToken(json As String)
            Using doc = JsonDocument.Parse(json)
                Dim dataEl As JsonElement
                Dim tokEl As JsonElement
                If doc.RootElement.TryGetProperty("data", dataEl) AndAlso dataEl.ValueKind = JsonValueKind.Object AndAlso dataEl.TryGetProperty("accessToken", tokEl) Then
                    _accessToken = tokEl.GetString()
                End If
            End Using
        End Sub

        Private Async Function PostRawAsync(path As String, body As Object, useAuth As Boolean) As Task(Of String)
            Dim json = JsonSerializer.Serialize(body)
            Using req As New HttpRequestMessage(HttpMethod.Post, path)
                req.Content = New StringContent(json, Encoding.UTF8, "application/json")
                If useAuth AndAlso Not String.IsNullOrEmpty(_accessToken) Then
                    req.Headers.Authorization = New AuthenticationHeaderValue("Bearer", _accessToken)
                End If
                Using resp = Await _http.SendAsync(req)
                    Return Await resp.Content.ReadAsStringAsync()
                End Using
            End Using
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            _http.Dispose()
        End Sub
    End Class
End Namespace
