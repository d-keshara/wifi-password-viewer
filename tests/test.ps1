# Tests with made-up data only. No WiFi adapter needed. Run: powershell -ExecutionPolicy Bypass -File tests\test.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Add-Type -ReferencedAssemblies System.Xml -Path (Join-Path $root 'QrCode.cs'), (Join-Path $root 'Wlan.cs'), (Join-Path $root 'Profiles.cs')
$script:failed = 0; $script:passed = 0
function Check($Name, $Actual, $Expected) {
    if ($Actual -ceq $Expected) { $script:passed++ } else { $script:failed++; "FAIL $Name : got '$Actual', expected '$Expected'" }
}
function New-TestNetwork($Auth, $Encryption, $Key, $Protected = 'false', $OneX = 'false') {
    $shared = if ($Key) { "<sharedKey><protected>$Protected</protected><keyMaterial>$Key</keyMaterial></sharedKey>" }
    [Network]::FromXml("<WLANProfile xmlns='http://www.microsoft.com/networking/WLAN/profile/v1'><SSIDConfig><SSID><name>Test Net</name></SSID></SSIDConfig><MSM><security><authEncryption><authentication>$Auth</authentication><encryption>$Encryption</encryption><useOneX>$OneX</useOneX></authEncryption>$shared</security></MSM></WLANProfile>")
}

$p = New-TestNetwork 'WPA2PSK' 'AES' 'made-up-pass'
Check 'name' $p.Name 'Test Net'
Check 'password' $p.Password 'made-up-pass'
Check 'wpa2' $p.Security 'WPA2'
Check 'wpa2 qr' ($p.QrText()) 'WIFI:T:WPA;S:Test Net;P:made-up-pass;;'
Check 'wpa3' (New-TestNetwork 'WPA3SAE' 'AES' 'x1234567').Security 'WPA3'
$locked = New-TestNetwork 'WPA2PSK' 'AES' '01ABCDEF' 'true'
Check 'locked flag' $locked.Locked $true
Check 'locked hides blob' $locked.Password ''
Check 'locked has no qr' ($null -eq $locked.QrText() -or '' -eq $locked.QrText()) $true
$open = New-TestNetwork 'open' 'none' $null
Check 'open' $open.Security 'Open'
Check 'open qr' ($open.QrText()) 'WIFI:T:nopass;S:Test Net;;'
Check 'wep' (New-TestNetwork 'open' 'WEP' 'abcde').Security 'WEP'
$work = New-TestNetwork 'WPA2' 'AES' $null 'false' 'true'
Check 'work login' $work.Security 'Work or university login'
Check 'work has no qr' ($null -eq $work.QrText() -or '' -eq $work.QrText()) $true
$odd = New-Object Network -Property @{ Name = 'a;b'; Password = 'p\q:"r",s'; Security = 'WPA2' }
Check 'escaping' ($odd.QrText()) 'WIFI:T:WPA;S:a\;b;P:p\\q\:\"r\"\,s;;'

# QR codes: expected values were checked module by module against the uqr library (MIT)
$sha = [System.Security.Cryptography.SHA256]::Create()
function Get-Bits($Matrix) { $b = New-Object System.Text.StringBuilder; foreach ($c in $Matrix) { $null = $b.Append([int]$c) }; $b.ToString() }
$i = 0
foreach ($c in (Get-Content (Join-Path $PSScriptRoot 'qr-expected.json') -Raw -Encoding UTF8 | ConvertFrom-Json)) {
    $bytes = [Text.Encoding]::ASCII.GetBytes((Get-Bits ([QrCode]::Encode($c.text, $c.mask))))
    Check "qr $((++$i))" (-join ($sha.ComputeHash($bytes) | ForEach-Object { $_.ToString('x2') })) $c.sha256
}
Check 'auto mask size' ([QrCode]::Encode('WIFI:T:nopass;S:a;;', -1)).GetLength(0) 25
$tooLong = try { $null = [QrCode]::Encode(('a' * 214), -1); $false } catch { $true }
Check 'too long refused' $tooLong $true

"$script:passed passed, $script:failed failed"
if ($script:failed) { exit 1 }
