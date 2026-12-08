require_relative "steroid_auth"

puts "================================================"
puts "   Steroid Auth — Official Ruby Client          "
puts "   Endpoint: https://steroidsauth.pages.dev     "
puts "================================================"

print "App Name (leave blank for Public App ID): "
app_name = ENV["STEROID_APP_NAME"] || gets.to_s.strip

client = if app_name.empty?
  print "Public App ID (app_...): "
  SteroidAuthClient.new(application_id: (ENV["STEROID_APP_ID"] || gets.to_s.strip), version: "1.0.0")
else
  print "Owner ID: "; owner_id = gets.to_s.strip
  print "Secret: "; secret = gets.to_s.strip
  SteroidAuthClient.new(name: app_name, owner_id: owner_id, secret: secret, version: "1.0.0")
end

init = client.initialize_app
puts "[+] Init: #{init["success"]} — #{init["message"]}"
exit 1 unless init["success"]

puts "\n[1] Login | [2] Register | [3] License Only | [4] Upgrade"
opt = gets.to_s.strip
if opt == "1"
  print "Username: "; u = gets.to_s.strip
  print "Password: "; p = gets.to_s.strip
  res = client.login(u, p)
elsif opt == "2"
  print "Username: "; u = gets.to_s.strip
  print "Password: "; p = gets.to_s.strip
  print "License Key (optional): "; k = gets.to_s.strip
  res = client.register(u, p, nil, k.empty? ? nil : k)
elsif opt == "4"
  print "Username: "; u = gets.to_s.strip
  print "License Key: "; k = gets.to_s.strip
  puts client.upgrade_license(u, k)
  exit 0
else
  print "License Key: "; k = gets.to_s.strip
  res = client.activate_license(k)
end

puts "[*] Auth: #{res["success"]} — #{res["message"]}"
if res["success"]
  loop do
    puts "\n[1] Check Session | [2] Fetch Variable | [0] Logout & Exit"
    ch = gets.to_s.strip
    if ch == "1" then puts client.check_session
    elsif ch == "2" then print "Variable key: "; puts client.get_variable(gets.to_s.strip)
    else client.logout; puts "[+] Logged out cleanly."; break
    end
  end
end
