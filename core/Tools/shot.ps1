# runs a build that takes a picture, with its window kept behind the others and never active
param([string]$exe, [string]$report, [int]$most = 60)
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class Back { [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int t, uint flags); }
'@
$before = [Back]::GetForegroundWindow()
$i = New-Object System.Diagnostics.ProcessStartInfo $exe, "-screen-width 1720 -screen-height 980 -screen-fullscreen 0 -logFile `"$report.log`" --self-test `"$report`" --sections Picture"
$i.UseShellExecute = $true; $i.WindowStyle = 'Minimized'
$p = [System.Diagnostics.Process]::Start($i); $end = (Get-Date).AddSeconds($most); $sent = $false; $front = 0; $n = 0
while (-not $p.HasExited -and (Get-Date) -lt $end) {
  $p.Refresh(); $h = $p.MainWindowHandle
  if ($h -ne [IntPtr]::Zero) {
    if (-not $sent) { $null = [Back]::SetWindowPos($h, [IntPtr]1, 0, 0, 0, 0, 0x13); $sent = $true }     # to the bottom, not moved, not activated
    $n++; if ([Back]::GetForegroundWindow() -eq $h) { $front++; $null = [Back]::SetForegroundWindow($before); $null = [Back]::SetWindowPos($h, [IntPtr]1, 0, 0, 0, 0, 0x13) }
  }
  Start-Sleep -Milliseconds 15
}
if (-not $p.HasExited) { Stop-Process -Id $p.Id; "TIMEOUT" }
"exit $($p.ExitCode); in front in $front of $n looks"
