# Captures one raw 100-byte sensor frame (command 0x04) from a WireView Pro II.
# Read-only. Usage: powershell -File tools/capture-frame.ps1 <output.bin>
param([Parameter(Mandatory)][string]$OutFile)

$dev = Get-CimInstance Win32_PnPEntity | Where-Object { $_.PNPDeviceID -like 'USB\VID_0483&PID_5740*' } | Select-Object -First 1
if (-not $dev -or $dev.Name -notmatch '\((COM\d+)\)') { throw 'WireView serial port not found.' }
$com = $Matches[1]
$mutex = New-Object System.Threading.Mutex($false, 'Global\Access_USB_Sensors')
if (-not $mutex.WaitOne(2000)) { throw 'Shared USB sensor lock busy.' }
$sp = New-Object System.IO.Ports.SerialPort $com, 115200, 'None', 8, 'One'
$sp.ReadTimeout = 500
try {
    $sp.Open(); $sp.DiscardInBuffer()
    $sp.Write([byte[]]@(4), 0, 1)
    $buf = New-Object byte[] 100; $got = 0
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($got -lt 100 -and $sw.ElapsedMilliseconds -lt 1000) {
        try { $got += $sp.Read($buf, $got, 100 - $got) } catch [TimeoutException] { break }
    }
    if ($got -ne 100) { throw "Expected 100 bytes, got $got." }
    [IO.File]::WriteAllBytes($OutFile, $buf)
    1..6 | ForEach-Object { $i = $_ - 1; "pin $_ mA: " + [BitConverter]::ToUInt32($buf, 16 + 12 * $i) }
    "total mA (offset 88): " + [BitConverter]::ToUInt32($buf, 88)
    "avg mV (offset 92): " + [BitConverter]::ToUInt16($buf, 92)
} finally { if ($sp.IsOpen) { $sp.Close() }; $sp.Dispose(); $mutex.ReleaseMutex() }
