-- Steroid Auth — Official Lua Client (https://steroidsauth.pages.dev)
-- Uses Lua standard library + curl CLI (works in standard Lua 5.3+/LuaJIT without external C rocks)

local SteroidAuth = {}
SteroidAuth.__index = SteroidAuth

local function esc(s)
    return (tostring(s or ""):gsub("\\", "\\\\"):gsub('"', '\\"'))
end

function SteroidAuth.new(cfg)
    local self = setmetatable({}, SteroidAuth)
    self.applicationId = cfg.applicationId or ""
    self.name = cfg.name or ""
    self.ownerId = cfg.ownerId or ""
    self.secret = cfg.secret or ""
    self.version = cfg.version or "1.0.0"
    self.baseUrl = (cfg.baseUrl or "https://steroidsauth.pages.dev"):gsub("/+$", "")
    self.hwid = cfg.hwid or ("hwid_lua_" .. tostring(os.time()))
    self.accessToken = nil
    return self
end

function SteroidAuth:_idPrefix()
    local parts = {}
    if self.applicationId ~= "" then table.insert(parts, '"applicationId":"' .. esc(self.applicationId) .. '"') end
    if self.name ~= "" then table.insert(parts, '"name":"' .. esc(self.name) .. '"') end
    if self.ownerId ~= "" then table.insert(parts, '"ownerId":"' .. esc(self.ownerId) .. '"') end
    if self.secret ~= "" then table.insert(parts, '"secret":"' .. esc(self.secret) .. '"') end
    return table.concat(parts, ",") .. (#parts > 0 and "," or "")
end

function SteroidAuth:_post(path, jsonBody, useAuth)
    local tmp = os.tmpname()
    local f = io.open(tmp, "w")
    f:write(jsonBody)
    f:close()

    local authHdr = (useAuth and self.accessToken) and (' -H "Authorization: Bearer ' .. self.accessToken .. '"') or ""
    local cmd = 'curl -s -X POST "' .. self.baseUrl .. path .. '" -H "Content-Type: application/json"' .. authHdr .. ' --data-binary "@' .. tmp .. '"'
    local handle = io.popen(cmd)
    local out = handle:read("*a")
    handle:close()
    os.remove(tmp)

    local tok = out:match('"accessToken"%s*:%s*"([^"]+)"')
    if tok then self.accessToken = tok end
    return out
end

function SteroidAuth:initialize()
    return self:_post("/api/v1/client/init", "{" .. self:_idPrefix() .. '"version":"' .. esc(self.version) .. '"}', false)
end

function SteroidAuth:login(username, password)
    return self:_post("/api/v1/client/login",
        "{" .. self:_idPrefix() .. '"username":"' .. esc(username) .. '","password":"' .. esc(password) .. '","hwid":"' .. esc(self.hwid) .. '","installationId":"' .. esc(self.hwid) .. '","version":"' .. esc(self.version) .. '"}', false)
end

function SteroidAuth:register(username, password, email, licenseKey)
    return self:_post("/api/v1/client/register",
        "{" .. self:_idPrefix() .. '"username":"' .. esc(username) .. '","password":"' .. esc(password) .. '","email":"' .. esc(email or "") .. '","licenseKey":"' .. esc(licenseKey or "") .. '","hwid":"' .. esc(self.hwid) .. '","installationId":"' .. esc(self.hwid) .. '","version":"' .. esc(self.version) .. '"}', false)
end

function SteroidAuth:activateLicense(licenseKey)
    return self:_post("/api/v1/client/license/activate",
        "{" .. self:_idPrefix() .. '"licenseKey":"' .. esc(licenseKey) .. '","hwid":"' .. esc(self.hwid) .. '","installationId":"' .. esc(self.hwid) .. '","version":"' .. esc(self.version) .. '"}', false)
end

function SteroidAuth:checkSession()
    return self:_post("/api/v1/client/session/check", "{}", true)
end

function SteroidAuth:logout()
    local r = self:_post("/api/v1/client/logout", "{}", true)
    self.accessToken = nil
    return r
end

return SteroidAuth
