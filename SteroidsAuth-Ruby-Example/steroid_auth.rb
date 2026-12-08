require "json"
require "net/http"
require "securerandom"
require "uri"

class SteroidAuthClient
  attr_reader :hwid, :access_token, :current_user

  def initialize(application_id: "", name: "", owner_id: "", secret: "", version: "1.0.0", base_url: "https://steroidsauth.pages.dev", hwid: nil)
    @application_id = application_id.strip
    @name = name.strip
    @owner_id = owner_id.strip
    @secret = secret.strip
    @version = version.strip
    @base_url = base_url.sub(%r{/+$}, "")
    @hwid = hwid || "hwid_#{SecureRandom.hex(12)}"
    @access_token = nil
    @current_user = nil
  end

  def identity
    out = {}
    out["applicationId"] = @application_id unless @application_id.empty?
    out["name"] = @name unless @name.empty?
    out["ownerId"] = @owner_id unless @owner_id.empty?
    out["secret"] = @secret unless @secret.empty?
    out
  end

  def initialize_app
    post("/api/v1/client/init", identity.merge("version" => @version))
  end

  def login(username, password)
    res = post("/api/v1/client/login", identity.merge("username" => username, "password" => password, "hwid" => @hwid, "installationId" => @hwid, "version" => @version))
    capture_session(res)
    res
  end

  def register(username, password, email = nil, license_key = nil)
    res = post("/api/v1/client/register", identity.merge("username" => username, "password" => password, "email" => email, "licenseKey" => license_key, "hwid" => @hwid, "installationId" => @hwid, "version" => @version))
    capture_session(res)
    res
  end

  def activate_license(license_key, username = nil)
    res = post("/api/v1/client/license/activate", identity.merge("licenseKey" => license_key, "username" => username, "hwid" => @hwid, "installationId" => @hwid, "version" => @version))
    capture_session(res)
    res
  end

  def upgrade_license(username, license_key)
    post("/api/v1/client/license/upgrade", identity.merge("username" => username, "licenseKey" => license_key))
  end

  def check_session
    post("/api/v1/client/session/check", {}, true)
  end

  def get_variable(key)
    post("/api/v1/client/variables/get", identity.merge("key" => key), !@access_token.nil?)
  end

  def logout
    res = post("/api/v1/client/logout", {}, true)
    @access_token = nil
    @current_user = nil
    res
  end

  private

  def capture_session(res)
    if res["success"] && res["data"].is_a?(Hash)
      @access_token = res["data"]["accessToken"]
      @current_user = res["data"]["user"]
    end
  end

  def post(path, payload, auth = false)
    uri = URI.parse("#{@base_url}#{path}")
    http = Net::HTTP.new(uri.host, uri.port)
    http.use_ssl = uri.scheme == "https"
    req = Net::HTTP::Post.new(uri.request_uri, { "Content-Type" => "application/json", "User-Agent" => "SteroidAuth-RubySDK/1.0" })
    req["Authorization"] = "Bearer #{@access_token}" if auth && @access_token
    req.body = JSON.generate(payload)
    JSON.parse(http.request(req).body)
  rescue StandardError => e
    { "success" => false, "message" => e.message }
  end
end
