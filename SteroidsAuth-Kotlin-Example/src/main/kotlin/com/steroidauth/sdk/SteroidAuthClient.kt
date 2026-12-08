package com.steroidauth.sdk

import java.net.URI
import java.net.http.HttpClient
import java.net.http.HttpRequest
import java.net.http.HttpResponse
import java.util.UUID

class SteroidAuthClient(
    private val applicationId: String = "",
    private val version: String = "1.0.0",
    baseUrl: String = "https://steroidsauth.pages.dev",
    private val name: String = "",
    private val ownerId: String = "",
    private val secret: String = ""
) {
    constructor(name: String, ownerId: String, secret: String, version: String, baseUrl: String = "https://steroidsauth.pages.dev") :
        this(applicationId = "", version = version, baseUrl = baseUrl, name = name, ownerId = ownerId, secret = secret)

    private val cleanBase = baseUrl.trimEnd('/')
    private val hwid = "hwid_" + UUID.randomUUID().toString().replace("-", "").take(24)
    private val http = HttpClient.newHttpClient()
    private var accessToken: String? = null

    private fun idFields(): String = buildString {
        if (applicationId.isNotBlank()) append(""""applicationId":"$applicationId",""")
        if (name.isNotBlank()) append(""""name":"$name",""")
        if (ownerId.isNotBlank()) append(""""ownerId":"$ownerId",""")
        if (secret.isNotBlank()) append(""""secret":"$secret",""")
    }

    fun initialize(): String = post("/api/v1/client/init", """{${idFields()}"version":"$version"}""", false)

    fun activateLicense(licenseKey: String, username: String? = null): String {
        val resp = post("/api/v1/client/license/activate",
            """{${idFields()}"licenseKey":"$licenseKey","username":"${username ?: ""}","hwid":"$hwid","installationId":"$hwid","version":"$version"}""", false)
        captureToken(resp)
        return resp
    }

    fun login(username: String, password: String): String {
        val resp = post("/api/v1/client/login",
            """{${idFields()}"username":"$username","password":"$password","hwid":"$hwid","installationId":"$hwid","version":"$version"}""", false)
        captureToken(resp)
        return resp
    }

    fun register(username: String, password: String, email: String = "", licenseKey: String = ""): String {
        val resp = post("/api/v1/client/register",
            """{${idFields()}"username":"$username","password":"$password","email":"$email","licenseKey":"$licenseKey","hwid":"$hwid","installationId":"$hwid","version":"$version"}""", false)
        captureToken(resp)
        return resp
    }

    fun upgradeLicense(username: String, licenseKey: String): String =
        post("/api/v1/client/license/upgrade", """{${idFields()}"username":"$username","licenseKey":"$licenseKey"}""", false)

    fun checkSession(): String = post("/api/v1/client/session/check", "{}", true)
    fun getVariable(key: String): String = post("/api/v1/client/variables/get", """{${idFields()}"key":"$key"}""", accessToken != null)
    fun logout(): String {
        val res = post("/api/v1/client/logout", "{}", true)
        accessToken = null
        return res
    }

    private fun captureToken(json: String) {
        Regex(""""accessToken":"([^"]+)"""").find(json)?.let { accessToken = it.groupValues[1] }
    }

    private fun post(path: String, body: String, auth: Boolean): String {
        val builder = HttpRequest.newBuilder().uri(URI.create(cleanBase + path)).header("User-Agent", "SteroidAuth-KotlinSDK/1.0").header("Content-Type", "application/json").POST(HttpRequest.BodyPublishers.ofString(body))
        if (auth && accessToken != null) builder.header("Authorization", "Bearer $accessToken")
        return http.send(builder.build(), HttpResponse.BodyHandlers.ofString()).body()
    }
}
