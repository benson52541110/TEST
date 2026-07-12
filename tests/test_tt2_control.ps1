$ErrorActionPreference = 'Stop'

Describe 'TT2 WinForms controller' {
    BeforeAll {
        . "$PSScriptRoot\..\tt2-control.ps1" -NoShow
    }

    It 'creates every automation checkbox unchecked' {
        $form = New-TT2ControlForm
        try {
            $form.Controls.Find('LiveCheckBox', $true).Checked | Should Be $false
            $form.Controls.Find('BattleTapCheckBox', $true).Checked | Should Be $false
            $form.Controls.Find('AutoLootCheckBox', $true).Checked | Should Be $false
            $form.Controls.Find('SkillTimingCheckBox', $true).Checked | Should Be $false
            $form.Controls.Find('PrestigeCheckBox', $true).Checked | Should Be $false
        }
        finally {
            $form.Dispose()
        }
    }

    It 'configures the default ADB path, device serial, and timer interval' {
        $form = New-TT2ControlForm
        try {
            $form.AdbPathTextBox.Text | Should Be 'C:\LDPlayer\LDPlayer14\adb.exe'
            $form.SerialTextBox.Text | Should Be 'emulator-5554'
            $form.TapTimer.Interval | Should Be 250
        }
        finally {
            $form.Dispose()
        }
    }

    It 'does not invoke ADB while the safe default controls are disabled' {
        $form = New-TT2ControlForm
        try {
            $form.Show()
            [System.Windows.Forms.Application]::DoEvents()
            $form.StartButton.PerformClick()
            $form.LiveCheckBox.Checked | Should Be $false
            $form.BattleTapCheckBox.Checked | Should Be $false
            $form.StatusTextBox.Text | Should Match 'Tap not sent'
        }
        finally {
            $form.Close()
            $form.Dispose()
        }
    }
}
