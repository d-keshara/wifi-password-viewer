# Turns a saved Windows profile into what the window shows, and into WiFi QR code text.

function ConvertFrom-ProfileXml([string]$Text) {
    $p = ([xml]$Text).WLANProfile
    $security = $p.MSM.security
    $auth = [string]$security.authEncryption.authentication
    $key = $security.sharedKey
    $locked = $key -and $key.protected -eq 'true'
    $password = if ($key -and -not $locked) { [string]$key.keyMaterial } else { '' }
    $type = if ($security.authEncryption.useOneX -eq 'true') { 'Work or university login' }
            elseif ($auth -like 'WPA3*') { 'WPA3' }
            elseif ($auth -like 'WPA2*') { 'WPA2' }
            elseif ($auth -like 'WPA*') { 'WPA' }
            elseif ($security.authEncryption.encryption -eq 'WEP') { 'WEP' }
            else { 'Open' }
    [pscustomobject]@{ Name = [string]$p.SSIDConfig.SSID.name; Password = $password; Security = $type; Locked = [bool]$locked }
}

# The text a phone camera understands as "join this WiFi"
function Get-WifiQrText($Network) {
    if ($Network.Security -eq 'Work or university login') { return $null }
    $esc = { param($s) $s -replace '([\\;,:"])', '\$1' }
    if ($Network.Security -eq 'Open') { return "WIFI:T:nopass;S:$(& $esc $Network.Name);;" }
    if (-not $Network.Password) { return $null }
    $t = if ($Network.Security -eq 'WEP') { 'WEP' } else { 'WPA' }
    "WIFI:T:$t;S:$(& $esc $Network.Name);P:$(& $esc $Network.Password);;"
}
