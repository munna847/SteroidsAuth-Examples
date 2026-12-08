use strict;
use warnings;
use FindBin;
use lib $FindBin::Bin;
use SteroidAuth;
use Data::Dumper;

print "================================================\n";
print "   Steroid Auth — Official Perl Client          \n";
print "   Endpoint: https://steroidsauth.pages.dev     \n";
print "================================================\n\n";

print "App Name (leave blank for Public App ID): ";
chomp(my $app_name = $ENV{STEROID_APP_NAME} || <STDIN> || '');
my $auth;
if ($app_name ne '') {
    print "Owner ID: "; chomp(my $owner = <STDIN> || '');
    print "Secret: "; chomp(my $secret = <STDIN> || '');
    $auth = SteroidAuth->new(name => $app_name, owner_id => $owner, secret => $secret, version => '1.0.0');
} else {
    print "Public Application ID (app_...): ";
    chomp(my $app_id = $ENV{STEROID_APP_ID} || <STDIN> || '');
    $auth = SteroidAuth->new(application_id => $app_id, version => '1.0.0');
}

my $init = $auth->initialize();
print Dumper($init);
exit 1 unless $init->{success};

print "\n[1] Login | [2] License Only: ";
chomp(my $opt = <STDIN> || '2');
my $res;
if ($opt eq '1') {
    print "Username: "; chomp(my $u = <STDIN> || '');
    print "Password: "; chomp(my $p = <STDIN> || '');
    $res = $auth->login($u, $p);
} else {
    print "License Key: "; chomp(my $k = <STDIN> || '');
    $res = $auth->activate_license($k);
}
print Dumper($res);
if ($res->{success}) {
    while (1) {
        print "\n[1] Check Session | [0] Logout & Exit: ";
        chomp(my $ch = <STDIN> || '0');
        if ($ch eq '1') { print Dumper($auth->check_session()); }
        else { $auth->logout(); print "[+] Logged out cleanly.\n"; last; }
    }
}
