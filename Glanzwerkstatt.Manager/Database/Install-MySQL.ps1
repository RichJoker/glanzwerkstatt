# Run once as the Windows user who will run the Manager, without elevation.
[CmdletBinding()]
param([string]$Archive)
$ErrorActionPreference = 'Stop'
$version = '8.4.13.1'
$sha256 = 'B96B13299BD0E74DEAF543AE77D7AEA5DAC57BFAE24AE30902D8899912A43382'
$package = "mysql-$version-winx64"
$profilePath = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Glanzwerkstatt.Manager'
$base = Join-Path $profilePath 'MySQL'
$engine = Join-Path $base $package
$bin = Join-Path $engine 'bin'
$server = Join-Path $bin 'mysqld.exe'
$client = Join-Path $bin 'mysql.exe'
$ini = Join-Path $base 'my.ini'
$data = Join-Path $base 'data'
$utf8 = [Text.UTF8Encoding]::new($false)
$port = 33307

Add-Type -AssemblyName System.Security
function Get-ManagerDbPassword([string]$key) {
    $file = Join-Path $base "$key.dpapi"
    if (Test-Path -LiteralPath $file) {
        $raw = [Security.Cryptography.ProtectedData]::Unprotect(
            [IO.File]::ReadAllBytes($file), $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
        return $utf8.GetString($raw)
    }
    $bytes = [byte[]]::new(32)
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $password = [Convert]::ToBase64String($bytes)
    $protected = [Security.Cryptography.ProtectedData]::Protect(
        $utf8.GetBytes($password), $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
    [IO.File]::WriteAllBytes($file, $protected)
    return $password
}

function Confirm-ManagerDatabases {
    foreach ($item in $accounts) {
        $config = @(
            '[client]', 'protocol=TCP', 'host=127.0.0.1', "port=$port", "user=$($item.user)",
            "password=$($item.password)", "database=$($item.database)", 'ssl-mode=VERIFY_CA',
            ('ssl-ca="' + $data.Replace('\','/') + '/ca.pem"'))
        [IO.File]::WriteAllLines($verifyConfig, [string[]]$config, $utf8)
        $query = "SELECT COUNT(*) FROM manager_state WHERE id=1; SELECT COUNT(*) FROM admins; SELECT COUNT(*) FROM documents;"
        $ready = [Diagnostics.Stopwatch]::StartNew()
        do {
            $rows = @(& $client "--defaults-file=$verifyConfig" --no-login-paths --connect-timeout=3 --batch --skip-column-names "--execute=$query" 2>$null)
            if ($LASTEXITCODE -eq 0 -and $rows.Count -eq 3 -and $rows[0] -eq '1') { break }
            if ($ready.Elapsed.TotalSeconds -gt 15) { throw 'MySQL-Verbindungstest fehlgeschlagen. Bitte server.err pruefen.' }
            Start-Sleep -Milliseconds 400
        } while ($true)
        Write-Output "$($item.database) bereit"
    }
}

if (Test-Path -LiteralPath (Join-Path $base 'installed')) {
    Write-Output 'MySQL ist bereits eingerichtet. Der Manager startet den Server bei Bedarf.'
    return
}
if ((Test-Path -LiteralPath $base) -and !(Test-Path -LiteralPath (Join-Path $base 'installing'))) {
    throw 'Unbekanntes MySQL-Verzeichnis. Vorhandene Daten bleiben unveraendert.'
}
$resume = $false
if ([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port -contains $port) {
    $listener = Get-NetTCPConnection -LocalPort $port -State Listen
    if (!(Test-Path -LiteralPath (Join-Path $base 'installing')) -or
        $listener.LocalAddress -ne '127.0.0.1' -or
        (Get-Process -Id $listener.OwningProcess).Path -ne $server) {
        throw "Port $port ist bereits belegt."
    }
    # Resume verification of our own server if setup was interrupted after launch.
    $resume = $true
}
[void][IO.Directory]::CreateDirectory($base)
$acl = Get-Acl -LiteralPath $base
$acl.SetAccessRuleProtection($true, $false)
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User
$acl.SetAccessRule([Security.AccessControl.FileSystemAccessRule]::new(
    $sid, 'FullControl', 'ContainerInherit,ObjectInherit', 'None', 'Allow'))
Set-Acl -LiteralPath $base -AclObject $acl
[IO.File]::WriteAllText((Join-Path $base 'installing'), $version, $utf8)

if (!(Test-Path -LiteralPath $server)) {
    if (!$Archive) {
        $Archive = Join-Path $base "$package.zip"
        Invoke-WebRequest "https://cdn.mysql.com/Downloads/MySQL-8.4/$package.zip" -OutFile $Archive -UseBasicParsing
    }
    if ((Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash -ne $sha256) {
        throw 'Pruefsumme des MySQL-Archivs stimmt nicht.'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($Archive, $base)
}
$settings = @"
[mysqld]
basedir="$($engine.Replace('\','/'))"
datadir="$($data.Replace('\','/'))"
log-error="$($base.Replace('\','/'))/server.err"
port=$port
bind-address=127.0.0.1
mysqlx=OFF
skip-name-resolve
skip-log-bin
require_secure_transport=ON
local_infile=OFF
secure-file-priv=NULL
max_allowed_packet=128M
max_connections=30
innodb_buffer_pool_size=64M
performance_schema=OFF
default-time-zone='+00:00'
"@
[IO.File]::WriteAllText($ini, $settings, $utf8)
$initLog = Join-Path $base 'initialize.err'
$bootstrap = Join-Path $base 'initial.sql'
$verifyConfig = Join-Path $base 'check.ini'
try {
    if (!(Test-Path -LiteralPath (Join-Path $data 'mysql.ibd'))) {
        $init = Start-Process -FilePath $server -WindowStyle Hidden -Wait -PassThru -WorkingDirectory $base -ArgumentList @(
            ('--defaults-file="' + $ini + '"'), '--initialize', ('--log-error="' + $initLog + '"'))
        if ($init.ExitCode -ne 0) { throw 'MySQL-Initialisierung fehlgeschlagen.' }
    }
    $rootPwd = Get-ManagerDbPassword 'owner'
    $appPwd = Get-ManagerDbPassword 'client'
    $qaPwd = Get-ManagerDbPassword 'test'
    $accounts = @(
        @{ database='glanzwerkstatt'; user='gw_manager'; password=$appPwd },
        @{ database='glanzwerkstatttest'; user='gw_test'; password=$qaPwd }
    )
    if ($resume) {
        Confirm-ManagerDatabases
        [IO.File]::Move((Join-Path $base 'installing'), (Join-Path $base 'installed'))
        return
    }
    # Bootstrap statements run before the listener accepts connections.
    $schema = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'schema.sql')) -replace '\r?\n\s*',' '
    $statements = @("ALTER USER 'root'@'localhost' IDENTIFIED BY '$rootPwd';")
    foreach ($item in $accounts) {
        $db = $item.database
        $account = "'$($item.user)'@'127.0.0.1'"
        $statements += "CREATE DATABASE IF NOT EXISTS $db CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_as_ci;"
        $statements += "USE $db;"
        foreach ($sql in $schema.Split(';')) { if ($sql.Trim()) { $statements += $sql.Trim() + ';' } }
        $statements += "CREATE USER IF NOT EXISTS $account IDENTIFIED BY '$($item.password)' REQUIRE SSL;"
        $statements += "GRANT SELECT, INSERT, UPDATE, DELETE ON $db.admins TO $account;"
        $statements += "GRANT SELECT, INSERT, UPDATE, DELETE ON $db.documents TO $account;"
        $statements += "GRANT SELECT, UPDATE ON $db.manager_state TO $account;"
    }
    [IO.File]::WriteAllLines($bootstrap, [string[]]$statements, $utf8)
    $process = Start-Process -FilePath $server -WindowStyle Hidden -PassThru -WorkingDirectory $base -ArgumentList @(
        ('--defaults-file="' + $ini + '"'), ('--init-file="' + $bootstrap + '"'))
    $timer = [Diagnostics.Stopwatch]::StartNew()
    while (!([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port -contains $port)) {
        if ($process.HasExited -or $timer.Elapsed.TotalSeconds -gt 40) { throw 'MySQL-Start fehlgeschlagen. Bitte server.err pruefen.' }
        Start-Sleep -Milliseconds 250
    }
    Confirm-ManagerDatabases
    [IO.File]::Move((Join-Path $base 'installing'), (Join-Path $base 'installed'))
}
finally {
    foreach ($file in @($bootstrap, $verifyConfig, $initLog)) {
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file -Force }
    }
}
