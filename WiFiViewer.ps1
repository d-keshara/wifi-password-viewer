# WiFi Viewer: shows the WiFi networks this computer has saved, with their passwords.
# Reads only this computer. Saves nothing and sends nothing.
param(
    [switch]$Demo,          # made-up networks, for screenshots
    [string]$Snapshot       # with -Demo: draw the window to this PNG and exit
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Path (Join-Path $PSScriptRoot 'Wlan.cs'), (Join-Path $PSScriptRoot 'QrCode.cs')
[System.Windows.Forms.Application]::EnableVisualStyles()
. (Join-Path $PSScriptRoot 'Profiles.ps1')

function New-QrImage([string]$Text) {
    $m = [QrCode]::Encode($Text, -1)
    $n = $m.GetLength(0)
    $scale = [Math]::Floor(300 / ($n + 8))
    $image = New-Object System.Drawing.Bitmap ([int](($n + 8) * $scale)), ([int](($n + 8) * $scale))
    $g = [System.Drawing.Graphics]::FromImage($image)
    $g.Clear([System.Drawing.Color]::White)
    for ($y = 0; $y -lt $n; $y++) {
        for ($x = 0; $x -lt $n; $x++) {
            if ($m[$y, $x]) { $g.FillRectangle([System.Drawing.Brushes]::Black, ($x + 4) * $scale, ($y + 4) * $scale, $scale, $scale) }
        }
    }
    $g.Dispose()
    $image
}

function Get-Networks {
    if ($Demo) {
        return @(
            [pscustomobject]@{ Name = 'Home Fibre'; Password = 'sunny-mango-4821'; Security = 'WPA2'; Locked = $false }
            [pscustomobject]@{ Name = 'Cafe Lanka'; Password = 'welcome2026'; Security = 'WPA2'; Locked = $false }
            [pscustomobject]@{ Name = 'Campus'; Password = ''; Security = 'Work or university login'; Locked = $false }
            [pscustomobject]@{ Name = 'Bus Stand Free'; Password = ''; Security = 'Open'; Locked = $false }
        )
    }
    [Wlan]::Profiles() | ForEach-Object { ConvertFrom-ProfileXml $_ } | Sort-Object Name -Unique
}

# ---------- window ----------
$navy = [System.Drawing.Color]::FromArgb(12, 26, 58)
$form = New-Object System.Windows.Forms.Form
$form.Text = 'WiFi Viewer - D Kezara'
$form.ClientSize = '900, 500'
$form.MinimumSize = '916, 539'
$form.StartPosition = 'CenterScreen'
$form.BackColor = [System.Drawing.Color]::White
$form.Font = New-Object System.Drawing.Font 'Segoe UI', 10

function Add-Control($Type, $Props) {
    $c = New-Object "System.Windows.Forms.$Type"
    foreach ($k in $Props.Keys) { $c.$k = $Props[$k] }
    $form.Controls.Add($c)
    $c
}
function Add-Button($Text, $X, $Y, $W) {
    Add-Control Button @{ Text = $Text; Location = "$X, $Y"; Size = "$W, 34"; FlatStyle = 'Flat'; Anchor = 'Bottom, Left' }
}

$null = Add-Control Label @{ Text = 'Search'; Location = '16, 20'; AutoSize = $true }
$search = Add-Control TextBox @{ Location = '80, 17'; Size = '466, 26'; Anchor = 'Top, Left, Right' }

$grid = Add-Control DataGridView @{
    Location = '16, 56'; Size = '530, 364'; Anchor = 'Top, Bottom, Left, Right'
    ReadOnly = $true; AllowUserToAddRows = $false; AllowUserToDeleteRows = $false; AllowUserToResizeRows = $false
    RowHeadersVisible = $false; MultiSelect = $false; SelectionMode = 'FullRowSelect'
    BackgroundColor = [System.Drawing.Color]::White; BorderStyle = 'FixedSingle'; AutoSizeColumnsMode = 'Fill'
    ColumnHeadersHeightSizeMode = 'DisableResizing'; ColumnHeadersHeight = 32; ClipboardCopyMode = 'Disable'
}
$grid.RowTemplate.Height = 30
$grid.DefaultCellStyle.SelectionBackColor = $navy
$null = $grid.Columns.Add('name', 'Network')
$null = $grid.Columns.Add('password', 'Password')
$null = $grid.Columns.Add('security', 'Security')

$show = Add-Button 'Show password' 16 432 140
$copy = Add-Button 'Copy password' 164 432 140
$reload = Add-Button 'Refresh' 312 432 100
$admin = Add-Button 'Run as administrator' 420 432 170
$status = Add-Control Label @{ Location = '16, 474'; Size = '868, 20'; Anchor = 'Bottom, Left, Right'; ForeColor = [System.Drawing.Color]::DimGray }

$picture = Add-Control PictureBox @{ Location = '566, 56'; Size = '318, 318'; SizeMode = 'CenterImage'; Anchor = 'Top, Right'; BorderStyle = 'FixedSingle' }
$caption = Add-Control Label @{ Location = '566, 382'; Size = '318, 44'; TextAlign = 'TopCenter'; Anchor = 'Top, Right' }

$script:networks = @()
$script:revealed = $null      # name of the one network whose password is visible

function Get-Selected { if ($grid.SelectedRows.Count) { $grid.SelectedRows[0].Tag } }

function Update-Side {
    $n = Get-Selected
    if ($picture.Image) { $picture.Image.Dispose(); $picture.Image = $null }
    $visible = $n -and $script:revealed -eq $n.Name
    $show.Enabled = $copy.Enabled = [bool]($n -and $n.Password)
    $show.Text = if ($visible) { 'Hide password' } else { 'Show password' }
    foreach ($row in $grid.Rows) {
        $x = $row.Tag
        $row.Cells['password'].Value = if ($x.Locked) { 'locked' } elseif (-not $x.Password) { '-' }
                                       elseif ($script:revealed -eq $x.Name) { $x.Password } else { [string]::new([char]0x2022, 10) }
    }
    # The code holds the password, so it appears only after "Show password" (open networks have none)
    $text = if ($n) { Get-WifiQrText $n }
    if ($text -and ($visible -or $n.Security -eq 'Open')) {
        try { $picture.Image = New-QrImage $text; $caption.Text = "Point a phone camera here to join $($n.Name)." }
        catch { $caption.Text = 'This one is too long for a QR code.' }
    } elseif ($text) { $caption.Text = 'Press "Show password" to see the QR code for joining.' }
    else { $caption.Text = 'No QR code for this network.' }
}

function Update-List {
    $grid.Rows.Clear()
    foreach ($n in $script:networks) {
        if ($search.Text -and $n.Name.IndexOf($search.Text, [StringComparison]::OrdinalIgnoreCase) -lt 0) { continue }
        $i = $grid.Rows.Add($n.Name, '', $n.Security)
        $grid.Rows[$i].Tag = $n
    }
    Update-Side
}

function Read-Saved {
    $script:revealed = $null
    try {
        $script:networks = @(Get-Networks)
        $locked = @($script:networks | Where-Object Locked).Count
        $admin.Visible = $locked -gt 0
        $status.Text = if ($locked) { "$($script:networks.Count) saved networks. $locked are locked: press Run as administrator." }
                       else { "$($script:networks.Count) saved networks. Nothing is saved or sent by this app." }
    } catch {
        $script:networks = @(); $admin.Visible = $false
        $status.Text = $_.Exception.GetBaseException().Message
    }
    Update-List
}

$search.Add_TextChanged({ $script:revealed = $null; Update-List })
$grid.Add_SelectionChanged({
    $n = Get-Selected
    if ($n -and $script:revealed -ne $n.Name) { $script:revealed = $null }
    Update-Side
})
$show.Add_Click({
    $n = Get-Selected
    $script:revealed = if ($script:revealed -eq $n.Name) { $null } else { $n.Name }
    Update-Side
})
$copy.Add_Click({
    $n = Get-Selected
    # Ask Windows to keep this out of clipboard history and cloud sync
    $data = New-Object System.Windows.Forms.DataObject
    $data.SetText($n.Password)
    $data.SetData('ExcludeClipboardContentFromMonitorProcessing', (New-Object System.IO.MemoryStream (, [byte[]](0, 0, 0, 0))))
    [System.Windows.Forms.Clipboard]::SetDataObject($data, $true)
    $status.Text = "Password for $($n.Name) copied."
})
$reload.Add_Click({ Read-Saved })
$admin.Add_Click({
    try {
        Start-Process powershell.exe -Verb RunAs -ArgumentList "-NoProfile -ExecutionPolicy Bypass -STA -File `"$PSCommandPath`""
        $form.Close()
    } catch { $status.Text = 'Administrator access was not given.' }
})

if ($Snapshot) {
    $form.Show(); Read-Saved
    $show.PerformClick(); [System.Windows.Forms.Application]::DoEvents()
    $bitmap = New-Object System.Drawing.Bitmap $form.Width, $form.Height
    $form.DrawToBitmap($bitmap, (New-Object System.Drawing.Rectangle 0, 0, $form.Width, $form.Height))
    $bitmap.Save($Snapshot)
    $form.Close()
    return
}
$form.Add_Shown({ Read-Saved })
$null = $form.ShowDialog()
