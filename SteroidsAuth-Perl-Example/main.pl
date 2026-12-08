use strict;
use warnings;
use FindBin;
use lib $FindBin::Bin;
use SteroidAuth;
use Data::Dumper;

print "=== Steroid Auth — Official Perl Example (https://steroidsauth.pages.dev) ===\n";
print "Public Application ID (app_...): ";
chomp(my $app_id = $ENV{STEROID_APP_ID} || <STDIN> || '');

my $auth = SteroidAuth->new(application_id => $app_id, version => '1.0.0');
print Dumper($auth->initialize());

print "1. Login | 2. License Only: ";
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
    print Dumper($auth->check_session());
    $auth->logout();
}
