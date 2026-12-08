local SteroidAuth = require("steroid_auth")

print("================================================")
print("   Steroid Auth — Official Lua Client           ")
print("   Endpoint: https://steroidsauth.pages.dev     ")
print("================================================")

io.write("App Name (leave blank for Public App ID): ")
local appName = io.read("*l") or ""

local auth
if appName ~= "" then
    io.write("Owner ID: "); local ownerId = io.read("*l") or ""
    io.write("Secret: "); local secret = io.read("*l") or ""
    auth = SteroidAuth.new({ name = appName, ownerId = ownerId, secret = secret, version = "1.0.0" })
else
    io.write("Public Application ID (app_...): "); local appId = io.read("*l") or ""
    auth = SteroidAuth.new({ applicationId = appId, version = "1.0.0" })
end

local init = auth:initialize()
print("[+] Init -> " .. init)
if not init:find('"success":true') then return end

io.write("\n[1] Login | [2] Register | [3] License Only: ")
local opt = io.read("*l") or "3"
local res
if opt == "1" then
    io.write("Username: "); local u = io.read("*l")
    io.write("Password: "); local p = io.read("*l")
    res = auth:login(u, p)
elseif opt == "2" then
    io.write("Username: "); local u = io.read("*l")
    io.write("Password: "); local p = io.read("*l")
    io.write("License Key (optional): "); local k = io.read("*l")
    res = auth:register(u, p, "", k)
else
    io.write("License Key: "); local k = io.read("*l")
    res = auth:activateLicense(k)
end

print("[*] Auth -> " .. res)
if res:find('"success":true') then
    while true do
        io.write("\n[1] Verify Session | [0] Logout & Exit: ")
        local ch = io.read("*l") or "0"
        if ch == "1" then print(auth:checkSession())
        else auth:logout(); print("[+] Logged out cleanly."); break end
    end
end
