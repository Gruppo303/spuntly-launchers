# Takes real screenshots of the Command Palette extension for the Store listing:
# PowerToys from winget, Spuntly from the Microsoft Store, the extension from the
# release's MSIX. Output: shots/*.png (1920x1080). Run by .github/workflows/screenshots.yml.
param([string]$Msix)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force shots | Out-Null

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Keys2 {
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  public static void Chord(params byte[] vks) {
    foreach (var k in vks) keybd_event(k, 0, 0, UIntPtr.Zero);
    System.Threading.Thread.Sleep(80);
    for (int i = vks.Length - 1; i >= 0; i--) keybd_event(vks[i], 0, 2, UIntPtr.Zero);
  }
}
'@

function Shot([string]$name) {
  $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
  $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
  $bmp.Save((Join-Path (Resolve-Path shots) "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose(); $bmp.Dispose()
  Write-Host "shot $name ($($b.Width)x$($b.Height))"
}
function Palette {
  # Win+Alt+Space, the Command Palette shortcut
  [Keys2]::Chord(0x5B, 0x12, 0x20)
  Start-Sleep 4
}
function TypeText([string]$text) {
  [System.Windows.Forms.SendKeys]::SendWait($text)
  Start-Sleep 3
}

try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { Write-Host "resolution: $_" }

winget install --id Microsoft.PowerToys -e --silent --accept-source-agreements --accept-package-agreements --disable-interactivity
try {
  winget install 9NHV4BRTW17K --source msstore --silent --accept-source-agreements --accept-package-agreements --disable-interactivity
} catch { Write-Host "Spuntly from the Store: $_" }

reg add "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock" /t REG_DWORD /f /v AllowDevelopmentWithoutDevLicense /d 1
Copy-Item $Msix layout.zip
Expand-Archive layout.zip -DestinationPath layout
Remove-Item layout/AppxBlockMap.xml, 'layout/[Content_Types].xml' -ErrorAction SilentlyContinue
Add-AppxPackage -Register (Resolve-Path layout/AppxManifest.xml)

& (Join-Path $PSScriptRoot 'diag.ps1')

$pt = @("$env:ProgramFiles\PowerToys\PowerToys.exe", "$env:LOCALAPPDATA\PowerToys\PowerToys.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
Write-Host "PowerToys: $pt"
Start-Process $pt
Start-Sleep 40
Get-Process | Where-Object { $_.ProcessName -like '*CmdPal*' -or $_.ProcessName -like 'PowerToys*' } | Format-Table ProcessName, Id

Get-Process PowerToys.Settings -ErrorAction SilentlyContinue | Stop-Process -Force
(New-Object -ComObject Shell.Application).MinimizeAll()
Start-Sleep 3
Shot '00-desktop'
Palette
Shot '01-palette'
TypeText 'Spuntly'
Shot '02-spuntly-commands'
[System.Windows.Forms.SendKeys]::SendWait('{ENTER}')
Start-Sleep 3
Shot '03-spuntly-page'
[System.Windows.Forms.SendKeys]::SendWait('{ESC}')
Start-Sleep 2
[System.Windows.Forms.SendKeys]::SendWait('{ESC}')
Start-Sleep 2
Palette
TypeText 'call Mark tomorrow at 9'
Shot '04-save-in-spuntly'
exit 0
