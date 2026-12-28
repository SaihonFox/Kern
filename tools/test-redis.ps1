# PowerShell 7. Запускать в отдельном процессе из корня репозитория после сборки.
param(
	[string]$RedisServer = 'redis-server',
	[string]$OpenSsl = 'openssl',
	[switch]$Full
)
$ErrorActionPreference = 'Stop'
$server = (Get-Command $RedisServer -CommandType Application).Source
$ssl = (Get-Command $OpenSsl -CommandType Application).Source
$work = [IO.Directory]::CreateTempSubdirectory('kern-redis-').FullName
$children = [Collections.Generic.List[Diagnostics.Process]]::new()

function Get-RedisTestPort {
	$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
	try {
		$listener.Start()
		return $listener.LocalEndpoint.Port
	} finally { $listener.Stop() }
}

function Start-RedisTestInstance([int]$Port, [string]$Extra) {
	$info = [Diagnostics.ProcessStartInfo]::new($server, '-')
	$info.WorkingDirectory = $work
	$info.UseShellExecute = $false
	$info.CreateNoWindow = $true
	$info.RedirectStandardInput = $true
	$info.StandardInputEncoding = [Text.UTF8Encoding]::new($false)
	$child = [Diagnostics.Process]::Start($info)
	$children.Add($child)
	$child.StandardInput.WriteLine(@"
bind 127.0.0.1
port $Port
maxclients 128
loglevel warning
save ""
appendonly no
$Extra
"@)
	$child.StandardInput.Close()
	for ($i = 0; $i -lt 100; $i++) {
		if ($child.HasExited) { throw "Redis завершился при запуске на порту $Port" }
		$socket = [Net.Sockets.TcpClient]::new()
		try { $socket.Connect('127.0.0.1', $Port); return }
		catch { Start-Sleep -Milliseconds 50 }
		finally { $socket.Dispose() }
	}
	throw "Redis не запустился на порту $Port"
}

try {
	$env:KERN_TEST_REDIS_PORT = Get-RedisTestPort
	Start-RedisTestInstance $env:KERN_TEST_REDIS_PORT ''
	$env:KERN_TEST_REDIS_AUTH_PORT = Get-RedisTestPort
	do { $env:KERN_TEST_REDIS_TLS_PORT = Get-RedisTestPort }
	while ($env:KERN_TEST_REDIS_TLS_PORT -eq $env:KERN_TEST_REDIS_AUTH_PORT)
	$env:KERN_TEST_REDIS_PASSWORD = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
	$env:KERN_TEST_REDIS_CA = Join-Path $work 'cert.pem'
	Push-Location $work
	try {
		& $ssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj '/CN=localhost' -addext 'subjectAltName=IP:127.0.0.1' -keyout key.pem -out cert.pem 2> openssl.log
		if ($LASTEXITCODE) { throw (Get-Content openssl.log -Raw) }
	} finally { Pop-Location }
	Start-RedisTestInstance $env:KERN_TEST_REDIS_AUTH_PORT @"
tls-port $env:KERN_TEST_REDIS_TLS_PORT
tls-cert-file cert.pem
tls-key-file key.pem
tls-ca-cert-file cert.pem
tls-auth-clients no
user default on >$env:KERN_TEST_REDIS_PASSWORD ~* +@all
user kern on >$env:KERN_TEST_REDIS_PASSWORD ~* +@all
"@
	$filter = @('--filter', 'FullyQualifiedName~Redis')
	$log = 'logs/redis.log'
	if ($Full) { $filter = @(); $log = 'logs/test.log' }
	dotnet test Kern.slnx --no-build @filter *> $log
	$result = $LASTEXITCODE
	Get-Content $log -Tail 15
	exit $result
} finally {
	foreach ($child in $children) {
		if (!$child.HasExited) { $child.Kill(); $child.WaitForExit() }
		$child.Dispose()
	}
	foreach ($name in 'cert.pem', 'key.pem', 'openssl.log') {
		$file = Join-Path $work $name
		if (Test-Path -LiteralPath $file) { [IO.File]::Delete($file) }
	}
	[IO.Directory]::Delete($work)
}
