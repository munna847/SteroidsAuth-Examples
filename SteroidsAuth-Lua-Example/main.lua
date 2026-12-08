local SteroidAuth = require("steroid_auth")

print("=== Steroid Auth — Official Lua Example (https://steroidsauth.pages.dev) ===")
io.write("Public Application ID (app_...): ")
local appId = io.read("*l") or ""

local auth = SteroidAuth.new({ applicationId = appId, version = "1.0.0", baseUrl = "https://steroidsauth.pages.dev" })
print("Init -> " .. auth:initialize())

io.write("1. Login | 2. Register | 3. License Only: ")
local opt = io.read("*l") or "3"
if opt == "1" then
    io.write("Username: "); local u = io.read("*l")
    io.write("Password: "); local p = io.read("*l")
    print("Login -> " .. auth:login(u, p))
elseif opt == "2" then
    io.write("Username: "); local u = io.read("*l")
    io.write("Password: "); local p = io.read("*l")
    io.write("License Key (optional): "); local k = io.read("*l")
    print("Register -> " .. auth:register(u, p, "", k))
else
    io.write("License Key: "); local k = io.read("*l")
    print("License -> " .. auth:activateLicense(k))
end

print("Session -> " .. auth:checkSession())
auth:logout()
