require_relative "steroid_auth"

puts "=== Steroid Auth — Official Ruby Example (https://steroidsauth.pages.dev) ==="
print "Public Application ID (app_...): "
app_id = ENV["STEROID_APP_ID"] || gets.to_s.strip

client = SteroidAuthClient.new(application_id: app_id, version: "1.0.0")
init = client.initialize_app
puts "Init: #{init["success"]} - #{init["message"]}"
exit 1 unless init["success"]

puts "1. Login | 2. Register | 3. License Only"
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
else
  print "License Key: "; k = gets.to_s.strip
  res = client.activate_license(k)
end

puts "Auth: #{res["success"]} - #{res["message"]}"
if res["success"]
  puts "Session: #{client.check_session}"
  client.logout
end
