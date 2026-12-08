package SteroidAuth;
use strict;
use warnings;
use HTTP::Tiny;
use JSON::PP qw(encode_json decode_json);

sub new {
    my ($class, %args) = @_;
    my $self = {
        application_id => $args{application_id} // '',
        name           => $args{name} // '',
        owner_id       => $args{owner_id} // '',
        secret         => $args{secret} // '',
        version        => $args{version} // '1.0.0',
        base_url       => ($args{base_url} // 'https://steroidsauth.pages.dev'),
        hwid           => $args{hwid} // ('hwid_perl_' . time()),
        access_token   => undef,
        http           => HTTP::Tiny->new(timeout => 20),
    };
    $self->{base_url} =~ s{/+$}{};
    return bless $self, $class;
}

sub _identity {
    my ($self) = @_;
    my %id;
    $id{applicationId} = $self->{application_id} if $self->{application_id} ne '';
    $id{name}          = $self->{name} if $self->{name} ne '';
    $id{ownerId}       = $self->{owner_id} if $self->{owner_id} ne '';
    $id{secret}        = $self->{secret} if $self->{secret} ne '';
    return %id;
}

sub initialize {
    my ($self) = @_;
    return $self->_post('/api/v1/client/init', { $self->_identity(), version => $self->{version} }, 0);
}

sub login {
    my ($self, $user, $pass) = @_;
    my $res = $self->_post('/api/v1/client/login', {
        $self->_identity(), username => $user, password => $pass, hwid => $self->{hwid}, installationId => $self->{hwid}, version => $self->{version}
    }, 0);
    $self->_capture($res);
    return $res;
}

sub activate_license {
    my ($self, $key) = @_;
    my $res = $self->_post('/api/v1/client/license/activate', {
        $self->_identity(), licenseKey => $key, hwid => $self->{hwid}, installationId => $self->{hwid}, version => $self->{version}
    }, 0);
    $self->_capture($res);
    return $res;
}

sub check_session { $_[0]->_post('/api/v1/client/session/check', {}, 1) }

sub logout {
    my ($self) = @_;
    my $res = $self->_post('/api/v1/client/logout', {}, 1);
    $self->{access_token} = undef;
    return $res;
}

sub _capture {
    my ($self, $res) = @_;
    if ($res->{success} && ref($res->{data}) eq 'HASH' && $res->{data}{accessToken}) {
        $self->{access_token} = $res->{data}{accessToken};
    }
}

sub _post {
    my ($self, $path, $body, $auth) = @_;
    my %hdr = ('Content-Type' => 'application/json', 'User-Agent' => 'SteroidAuth-PerlSDK/1.0');
    $hdr{Authorization} = "Bearer $self->{access_token}" if $auth && $self->{access_token};
    my $resp = $self->{http}->post("$self->{base_url}$path", { headers => \%hdr, content => encode_json($body) });
    return eval { decode_json($resp->{content}) } || { success => 0, message => $resp->{reason} };
}

1;
