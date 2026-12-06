# Purpose: drive the built app like a user (real cursor moves, mouse clicks, key
# presses via user32), screenshot each step, and check the app's own log for the
# expected hand-off events. Element positions come from UI Automation; the input
# itself is real OS mouse/keyboard input, not UIA Invoke.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class Input {
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, uint dx, uint dy, uint d, UIntPtr e);
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint f, UIntPtr e);
  public static void Click(int x, int y) { SetCursorPos(x, y); System.Threading.Thread.Sleep(150); mouse_event(2,0,0,0,UIntPtr.Zero); mouse_event(4,0,0,0,UIntPtr.Zero); }
  public static void Key(byte vk) { keybd_event(vk,0,0,UIntPtr.Zero); keybd_event(vk,0,2,UIntPtr.Zero); }
  public static void Drag(int x1, int y1, int x2, int y2) {
    SetCursorPos(x1, y1); System.Threading.Thread.Sleep(200); mouse_event(2,0,0,0,UIntPtr.Zero); System.Threading.Thread.Sleep(200);
    for (int i = 1; i <= 12; i++) { SetCursorPos(x1 + (x2 - x1) * i / 12, y1 + (y2 - y1) * i / 12); System.Threading.Thread.Sleep(40); }
    System.Threading.Thread.Sleep(200); mouse_event(4,0,0,0,UIntPtr.Zero); System.Threading.Thread.Sleep(300);
  }
  // Screen capture via GDI BitBlt with SRCCOPY|CAPTUREBLT so layered/popup windows (WinUI flyouts) are
  // included. Graphics.CopyFromScreen rejects the combined CopyPixelOperation value on .NET (invalid enum).
  [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
  [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
  [DllImport("gdi32.dll", SetLastError = true)] static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int rop);
  public static void Capture(IntPtr dst, int left, int top, int w, int h) {
    IntPtr screen = GetDC(IntPtr.Zero);
    try { if (!BitBlt(dst, 0, 0, w, h, screen, left, top, 0x00CC0020 | 0x40000000)) throw new Exception("BitBlt failed: " + Marshal.GetLastWin32Error()); }
    finally { ReleaseDC(IntPtr.Zero, screen); }
  }
}
"@
[Input]::SetProcessDPIAware() | Out-Null

$out = Join-Path $PWD 'ui-results'
New-Item -ItemType Directory -Force $out | Out-Null
$log = Join-Path $out 'app.log'
$env:EYEMOVIE_LOG = $log
$results = [ordered]@{}
$checks = New-Object System.Collections.Generic.List[object]

function Shot($name) {
  $b = [System.Windows.Forms.SystemInformation]::VirtualScreen
  $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $hdc = $g.GetHdc()
  try { [Input]::Capture($hdc, $b.Left, $b.Top, $b.Width, $b.Height) } finally { $g.ReleaseHdc($hdc) }  # BitBlt SRCCOPY|CAPTUREBLT
  $bmp.Save((Join-Path $out "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose(); $bmp.Dispose()
}
function Check($name, [bool]$ok, $detail) {
  $checks.Add([ordered]@{ name = $name; pass = $ok; detail = "$detail" })
  Write-Host ("[{0}] {1} {2}" -f ($(if ($ok) {'PASS'} else {'FAIL'})), $name, $detail)
}
function LogText { if (Test-Path $log) { Get-Content $log -Raw } else { '' } }
function WaitLog($pattern, $seconds) {
  $deadline = (Get-Date).AddSeconds($seconds)
  do { if ((LogText) -match $pattern) { return $true }; Start-Sleep -Milliseconds 200 } while ((Get-Date) -lt $deadline)
  return $false
}

$exe = Get-ChildItem src/IMovieWin/bin -Recurse -Filter EyeMovie.exe | Select-Object -First 1
if (-not $exe) { throw 'EyeMovie.exe not found under src/IMovieWin/bin' }
$results.exe = $exe.FullName
$results.screen = "$([System.Windows.Forms.SystemInformation]::VirtualScreen)"
$p = Start-Process $exe.FullName -PassThru
try {
  $deadline = (Get-Date).AddSeconds(90)
  while ($p.MainWindowHandle -eq 0 -and -not $p.HasExited -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 500; $p.Refresh() }
  Check 'window-opened' ($p.MainWindowHandle -ne 0) "hasExited=$($p.HasExited)"
  if ($p.MainWindowHandle -eq 0) { throw 'no main window' }
  [Input]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
  Start-Sleep -Seconds 2
  $root = [System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)

  function Find($id, $seconds = 10) {
    $cond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
    $deadline = (Get-Date).AddSeconds($seconds)
    do {
      $e = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
      if (-not $e) { $e = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond) }
      if ($e) { return $e }
      Start-Sleep -Milliseconds 300
    } while ((Get-Date) -lt $deadline)
    return $null
  }
  function ClickEl($e) { $r = $e.Current.BoundingRectangle; [Input]::Click([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) }

  Check 'log-launched' (WaitLog 'app: launched' 10) 'app wrote launch line'
  Shot '01-projects'

  foreach ($id in 'MediaTab','ProjectsTab','LibraryButton','SearchBox','CreateNewButton','ShareButton') {
    $e = Find $id 5
    $rect = if ($e) { "$($e.Current.BoundingRectangle)" } else { 'missing' }
    Check "element-$id" ($null -ne $e) $rect
  }
  # REA toolbar items that the original Projects capture does not show must be hidden here too.
  foreach ($id in 'AllProjectsButton','ToggleLibraryButton','ImportButton','ProgressButton','ProjectTitle') {
    $cond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
    $hit = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
    Check "hidden-in-projects-mode-$id" ($null -eq $hit) $(if ($hit) { "visible at $($hit.Current.BoundingRectangle)" } else { 'not shown' })
  }
  $search = Find 'SearchBox' 2
  if ($search) { $sr = $search.Current.BoundingRectangle; Check 'search-size-rea-137x22' ([math]::Abs($sr.Width - 137) -le 1 -and [math]::Abs($sr.Height - 22) -le 1) "$($sr.Width)x$($sr.Height)" }
  $share = Find 'ShareButton' 2
  if ($share) { Check 'share-disabled' (-not $share.Current.IsEnabled) "IsEnabled=$($share.Current.IsEnabled)" }

  # Mac-style window: no Windows title bar, red/yellow/green buttons at the very top, toolbar drags the window.
  $win = $root.Current.BoundingRectangle
  $wc = Find 'WindowClose' 5; $wz = Find 'WindowZoom' 5; $wm = Find 'WindowMinimize' 5
  Check 'mac-window-buttons' ($null -ne $wc -and $null -ne $wz -and $null -ne $wm) ''
  if ($wc) { $cr = $wc.Current.BoundingRectangle; Check 'mac-buttons-at-window-top' (($cr.Y - $win.Y) -lt 25) "buttonTop=$($cr.Y) windowTop=$($win.Y)" }
  $mt = (Find 'MediaTab').Current.BoundingRectangle; $zr = $wz.Current.BoundingRectangle
  $gx = [int](($zr.Right + $mt.Left) / 2); $gy = [int]($mt.Y + $mt.Height / 2)
  [Input]::Drag($gx, $gy, $gx + 150, $gy + 60)
  $win2 = $root.Current.BoundingRectangle
  Check 'toolbar-drags-window' ([math]::Abs(($win2.X - $win.X) - 150) -le 12 -and [math]::Abs(($win2.Y - $win.Y) - 60) -le 12) "moved $($win2.X - $win.X),$($win2.Y - $win.Y)"
  Shot '01b-dragged'
  ClickEl (Find 'WindowZoom'); Start-Sleep -Seconds 1
  $win3 = $root.Current.BoundingRectangle
  Check 'green-zooms' ((WaitLog 'zoom \(green\) -> Maximized' 5) -and $win3.Width -gt $win2.Width) "width $($win2.Width)->$($win3.Width)"
  Shot '01c-zoomed'
  ClickEl (Find 'WindowZoom'); Start-Sleep -Seconds 1
  Check 'green-restores' (WaitLog 'zoom \(green\) -> Restored' 5) "width now $($root.Current.BoundingRectangle.Width)"

  # Search: click the box and type with the keyboard.
  ClickEl (Find 'SearchBox')
  Start-Sleep -Milliseconds 300
  [System.Windows.Forms.SendKeys]::SendWait('News')
  Check 'search-handoff' (WaitLog 'projects-search query=News' 5) 'typed News'
  Shot '02-search'

  # Tabs and library hand-offs.
  ClickEl (Find 'MediaTab');      Check 'media-handoff' (WaitLog 'host: media-request' 5) ''
  ClickEl (Find 'LibraryButton'); Check 'library-handoff' (WaitLog 'project-library-request' 5) ''

  # Open picker, then cancel with Escape: no create hand-off may follow.
  ClickEl (Find 'CreateNewButton')
  $movie = Find 'ProjectTypeMovie' 5
  Check 'picker-opened' ($null -ne $movie -and (WaitLog 'picker: opened' 5)) $(if ($movie) { "$($movie.Current.BoundingRectangle)" } else { 'missing' })
  Start-Sleep -Milliseconds 600   # let the flyout finish its open transition before capturing
  Shot '03-picker'
  if ($movie) {
    # The picker must actually be visible in the capture: its background is light grey (#EEEEEE).
    $r = $movie.Current.BoundingRectangle
    $img = [System.Drawing.Bitmap]::FromFile((Join-Path $out '03-picker.png'))
    $px = $img.GetPixel([int]($r.X + 4), [int]($r.Y + $r.Height / 2)); $img.Dispose()
    Check 'picker-visible-in-screenshot' ($px.R -gt 200 -and $px.G -gt 200 -and $px.B -gt 200) "pixel=$($px.R),$($px.G),$($px.B)"
  }
  [Input]::Key(0x1B)  # Escape
  Check 'picker-escape-closed' (WaitLog 'picker: closed' 5) ''
  Start-Sleep -Milliseconds 600
  Check 'escape-no-create' (-not ((LogText) -match 'project-create-request')) ''
  Shot '04-after-escape'

  # Open again and choose Movie: hand-off must arrive only after the 250 ms settle.
  ClickEl (Find 'CreateNewButton')
  $movie = Find 'ProjectTypeMovie' 5
  ClickEl $movie
  Check 'create-handoff' (WaitLog 'project-create-request type=1' 5) ''
  $t = (LogText) -split "`n"
  $chose = ($t | Where-Object { $_ -match 'picker: chose type=1' } | Select-Object -First 1)
  $made = ($t | Where-Object { $_ -match 'project-create-request type=1' } | Select-Object -First 1)
  if ($chose -and $made) {
    $ms = ([datetime]::Parse(($made -split ' ')[0]) - [datetime]::Parse(($chose -split ' ')[0])).TotalMilliseconds
    Check 'settle-250ms' ($ms -ge 240 -and $ms -lt 1500) "delay=${ms}ms"
  }
  Shot '05-after-movie'

  # Trailer path.
  ClickEl (Find 'CreateNewButton')
  ClickEl (Find 'ProjectTypeTrailer' 5)
  Check 'trailer-handoff' (WaitLog 'project-create-request type=2' 5) ''
  Shot '06-after-trailer'
  Check 'no-unhandled' (-not ((LogText) -match ' E ')) 'no error lines in app log'
  # Red closes the app.
  ClickEl (Find 'WindowClose')
  $p.WaitForExit(8000) | Out-Null
  Check 'red-closes-window' $p.HasExited "hasExited=$($p.HasExited)"
}
catch {
  Check 'script-exception' $false $_.Exception.Message
  Shot '99-failure'
}
finally {
  if (-not $p.HasExited) { $p.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 2; if (-not $p.HasExited) { $p.Kill() } }
  $results.checks = $checks
  $results | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $out 'results.json')
}
$failed = @($checks | Where-Object { -not $_.pass })
if ($failed.Count -gt 0) { Write-Error "$($failed.Count) UI checks failed"; exit 1 }
