# Diagnostics: how Windows reports the Store version of Spuntly as the handler
# of spuntly:// and appunto:// (Install.HasHandler must see it).
Add-Type @'
using System; using System.Text; using System.Runtime.InteropServices;
public static class Assoc2 {
  [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
  public static extern int AssocQueryStringW(uint f, int s, string a, string x, StringBuilder o, ref uint n);
  public static string Q(uint f, int s, string a) { uint n = 2048; var sb = new StringBuilder(2048); int hr = AssocQueryStringW(f, s, a, null, sb, ref n); return "0x" + hr.ToString("X8") + " " + sb; }
}
'@
Get-AppxPackage | Where-Object { $_.Name -match 'Appunto|Spuntly' } | Format-List Name, PackageFamilyName, Version, InstallLocation
foreach ($p in Get-AppxPackage | Where-Object { $_.Name -match 'Appunto|Spuntly' }) {
  $m = Join-Path $p.InstallLocation 'AppxManifest.xml'
  if (Test-Path $m) { Select-String -Path $m -Pattern 'Protocol' | ForEach-Object { "  $($p.Name): $($_.Line.Trim())" } }
}
foreach ($s in 'spuntly', 'appunto') {
  Write-Host "== $s"
  foreach ($str in 1, 2, 4, 20, 21, 22) {
    foreach ($f in 0x1000, 0x1020) { Write-Host ("  str={0} flags=0x{1:X} -> {2}" -f $str, $f, [Assoc2]::Q($f, $str, $s)) }
  }
  reg query "HKCU\Software\Classes\$s" /s 2>&1 | Select-Object -First 15
  reg query "HKCR\$s" 2>&1 | Select-Object -First 6
  reg query "HKCU\Software\Microsoft\Windows\Shell\Associations\UrlAssociations\$s\UserChoice" 2>&1 | Select-Object -First 6
}
