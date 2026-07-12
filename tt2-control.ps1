[CmdletBinding()]
param(
    [switch]$NoShow
)

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

function Write-TT2Status {
    param(
        [System.Windows.Forms.Form]$Form,
        [string]$Message
    )

    $Form.StatusTextBox.AppendText("$(Get-Date -Format 'HH:mm:ss')  $Message`r`n")
}

function New-TT2ControlForm {
    $form = New-Object System.Windows.Forms.Form
    $form.Text = 'TT2 Control'
    $form.ClientSize = New-Object System.Drawing.Size(500, 420)
    $form.StartPosition = 'CenterScreen'
    $form.FormBorderStyle = 'FixedDialog'
    $form.MaximizeBox = $false

    $title = New-Object System.Windows.Forms.Label
    $title.Text = 'Tap Titans 2 controller'
    $title.Font = New-Object System.Drawing.Font('Segoe UI', 14, [System.Drawing.FontStyle]::Bold)
    $title.AutoSize = $true
    $title.Location = New-Object System.Drawing.Point(18, 16)
    $form.Controls.Add($title)

    $adbLabel = New-Object System.Windows.Forms.Label
    $adbLabel.Text = 'ADB path'
    $adbLabel.AutoSize = $true
    $adbLabel.Location = New-Object System.Drawing.Point(20, 60)
    $form.Controls.Add($adbLabel)

    $adbPath = New-Object System.Windows.Forms.TextBox
    $adbPath.Name = 'AdbPathTextBox'
    $adbPath.Text = 'C:\LDPlayer\LDPlayer14\adb.exe'
    $adbPath.Location = New-Object System.Drawing.Point(100, 56)
    $adbPath.Size = New-Object System.Drawing.Size(370, 23)
    $form.Controls.Add($adbPath)

    $serialLabel = New-Object System.Windows.Forms.Label
    $serialLabel.Text = 'Device serial'
    $serialLabel.AutoSize = $true
    $serialLabel.Location = New-Object System.Drawing.Point(20, 91)
    $form.Controls.Add($serialLabel)

    $serial = New-Object System.Windows.Forms.TextBox
    $serial.Name = 'SerialTextBox'
    $serial.Text = 'emulator-5554'
    $serial.Location = New-Object System.Drawing.Point(100, 87)
    $serial.Size = New-Object System.Drawing.Size(370, 23)
    $form.Controls.Add($serial)

    $featureLabel = New-Object System.Windows.Forms.Label
    $featureLabel.Text = 'Features (all begin disabled)'
    $featureLabel.AutoSize = $true
    $featureLabel.Location = New-Object System.Drawing.Point(20, 125)
    $form.Controls.Add($featureLabel)

    $features = @(
        @{ Name = 'LiveCheckBox'; Text = 'Live'; Point = (New-Object System.Drawing.Point(25, 150)) },
        @{ Name = 'BattleTapCheckBox'; Text = 'Enable battle tapping'; Point = (New-Object System.Drawing.Point(115, 150)) },
        @{ Name = 'AutoLootCheckBox'; Text = 'Auto loot (status only)'; Point = (New-Object System.Drawing.Point(25, 180)) },
        @{ Name = 'SkillTimingCheckBox'; Text = 'Skill timing (status only)'; Point = (New-Object System.Drawing.Point(230, 180)) },
        @{ Name = 'PrestigeCheckBox'; Text = 'Prestige (status only)'; Point = (New-Object System.Drawing.Point(25, 210)) }
    )

    foreach ($feature in $features) {
        $checkBox = New-Object System.Windows.Forms.CheckBox
        $checkBox.Name = $feature.Name
        $checkBox.Text = $feature.Text
        $checkBox.Checked = $false
        $checkBox.AutoSize = $true
        $checkBox.Location = $feature.Point
        $form.Controls.Add($checkBox)
    }

    $startButton = New-Object System.Windows.Forms.Button
    $startButton.Name = 'StartButton'
    $startButton.Text = 'Start'
    $startButton.Location = New-Object System.Drawing.Point(25, 250)
    $startButton.Size = New-Object System.Drawing.Size(90, 30)
    $form.Controls.Add($startButton)

    $stopButton = New-Object System.Windows.Forms.Button
    $stopButton.Name = 'StopButton'
    $stopButton.Text = 'Stop'
    $stopButton.Location = New-Object System.Drawing.Point(125, 250)
    $stopButton.Size = New-Object System.Drawing.Size(90, 30)
    $form.Controls.Add($stopButton)

    $status = New-Object System.Windows.Forms.TextBox
    $status.Name = 'StatusTextBox'
    $status.Multiline = $true
    $status.ReadOnly = $true
    $status.ScrollBars = 'Vertical'
    $status.Location = New-Object System.Drawing.Point(25, 300)
    $status.Size = New-Object System.Drawing.Size(445, 95)
    $form.Controls.Add($status)

    $timer = New-Object System.Windows.Forms.Timer
    $timer.Interval = 250
    $timer.Tag = $form

    $form | Add-Member -NotePropertyName AdbPathTextBox -NotePropertyValue $adbPath
    $form | Add-Member -NotePropertyName SerialTextBox -NotePropertyValue $serial
    $form | Add-Member -NotePropertyName LiveCheckBox -NotePropertyValue $form.Controls['LiveCheckBox']
    $form | Add-Member -NotePropertyName BattleTapCheckBox -NotePropertyValue $form.Controls['BattleTapCheckBox']
    $form | Add-Member -NotePropertyName StatusTextBox -NotePropertyValue $status
    $form | Add-Member -NotePropertyName StartButton -NotePropertyValue $startButton
    $form | Add-Member -NotePropertyName StopButton -NotePropertyValue $stopButton
    $form | Add-Member -NotePropertyName TapTimer -NotePropertyValue $timer
    $form | Add-Member -NotePropertyName Running -NotePropertyValue $false

    foreach ($feature in $features) {
        $checkBox = $form.Controls[$feature.Name]
        $checkBox.Add_CheckedChanged({
            param($sender, $eventArgs)
            $state = if ($this.Checked) { 'enabled' } else { 'disabled' }
            Write-TT2Status -Form $sender.FindForm() -Message "$($sender.Text): $state"
        })
    }

    $startButton.Add_Click({
        param($sender, $eventArgs)
        $controlForm = $sender.FindForm()
        $controlForm.Running = $true
        $controlForm.TapTimer.Start()
        Write-TT2Status -Form $controlForm -Message 'Controller running. Tap not sent until both Live and Enable battle tapping are checked.'
    })

    $stopButton.Add_Click({
        param($sender, $eventArgs)
        $controlForm = $sender.FindForm()
        $controlForm.Running = $false
        $controlForm.TapTimer.Stop()
        Write-TT2Status -Form $controlForm -Message 'Controller stopped. Tap not sent.'
    })

    $timer.Add_Tick({
        param($sender, $eventArgs)
        $controlForm = $sender.Tag
        if (-not ($controlForm.Running -and $controlForm.LiveCheckBox.Checked -and $controlForm.BattleTapCheckBox.Checked)) {
            return
        }

        $adb = $controlForm.AdbPathTextBox.Text.Trim()
        if (-not (Test-Path -LiteralPath $adb -PathType Leaf)) {
            Write-TT2Status -Form $controlForm -Message "ADB not found: $adb"
            $sender.Stop()
            return
        }

        try {
            & $adb -s $controlForm.SerialTextBox.Text.Trim() shell input tap 360 640 | Out-Null
            Write-TT2Status -Form $controlForm -Message 'Battle tap sent at 360, 640.'
        }
        catch {
            Write-TT2Status -Form $controlForm -Message "ADB tap failed: $($_.Exception.Message)"
            $sender.Stop()
        }
    })

    Write-TT2Status -Form $form -Message 'Ready. Live and battle tapping are disabled; no tap will be sent.'
    return $form
}

if (-not $NoShow) {
    [System.Windows.Forms.Application]::EnableVisualStyles()
    $mainForm = New-TT2ControlForm
    [void][System.Windows.Forms.Application]::Run($mainForm)
    $mainForm.Dispose()
}
