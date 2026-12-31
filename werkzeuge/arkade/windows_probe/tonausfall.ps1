# Weisung ARK-111: stellt Nicos Tonausfall (ARK-102) auf einem echten Windows nach. Haengt das alte Programm beim Schliessen, bleibt es laufen,
# dann startet dasselbe Spiel neu. Gesucht: "WASAPI: Initialize failed", Ersatztreiber (Dummy), danach auch fuer andere Programme kein Ton.
# Aufruf (Windows PowerShell, Verwalter): tonausfall.ps1 -Ordner "<entpacktes Testprogramm>" [-Laeufe 12]
# Neben Godots eigenen Meldungen fragt ein zweites, unabhaengiges Programm (TonTest) Windows nach dem Ton: Rueckgabe beim Oeffnen und Pegel.
param([string]$Ordner, [int]$Laeufe = 12)
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath "$Ordner\ArkadeWirt.exe").Path
$paket = Join-Path (Split-Path $exe) 'paket'
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Aufzaehler { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAufzaehler {
  [PreserveSig] int EnumAudioEndpoints(int f, int m, out IntPtr p); [PreserveSig] int GetDefaultAudioEndpoint(int f, int r, out IGeraet g); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGeraet {
  [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IClient {
  [PreserveSig] int Initialize(int art, int flags, long puffer, long periode, IntPtr format, IntPtr sitzung);
  [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n);
  [PreserveSig] int IsFormatSupported(int art, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f); }
[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPegel {
  [PreserveSig] int GetPeakValue(out float p); }
public static class TonTest {
  static IGeraet Geraet(out int hr) { IGeraet g; hr = ((IAufzaehler)new Aufzaehler()).GetDefaultAudioEndpoint(0, 0, out g); return g; }
  // ein fremdes Programm will Ton: 0x00000000 heisst, Windows gibt ihn
  public static string Oeffnen() { int hr; var g = Geraet(out hr); if (hr != 0) return "Geraet 0x" + hr.ToString("X8");
    var iid = typeof(IClient).GUID; object o; hr = g.Activate(ref iid, 23, IntPtr.Zero, out o); if (hr != 0) return "Activate 0x" + hr.ToString("X8");
    var c = (IClient)o; IntPtr f; hr = c.GetMixFormat(out f); if (hr != 0) return "MixFormat 0x" + hr.ToString("X8");
    hr = c.Initialize(0, 0, 0, 0, f, IntPtr.Zero); Marshal.FreeCoTaskMem(f); Marshal.FinalReleaseComObject(o); return "0x" + hr.ToString("X8"); }
  // hoechster Pegel, den Windows in ms Millisekunden wirklich ausgibt
  public static float Pegel(int ms) { int hr; var g = Geraet(out hr); if (hr != 0) return -1; var iid = typeof(IPegel).GUID; object o;
    if (g.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) return -1; float h = 0;
    for (int t = 0; t < ms; t += 20) { float p; ((IPegel)o).GetPeakValue(out p); h = Math.Max(h, p); System.Threading.Thread.Sleep(20); } return h; }
}
'@
$script:nr = 0; $script:funde = @()
function Zeilen($log) { try { $f = [IO.File]::Open($log, 'Open', 'Read', 'ReadWrite'); $r = New-Object IO.StreamReader $f; $t = $r.ReadToEnd(); $r.Close(); $t } catch { '' } }
function Wirte { @(Get-Process ArkadeWirt -ErrorAction SilentlyContinue).Count }
function Starten($mehr = '') {
    $script:nr++; $log = Join-Path (Split-Path $exe) "ton_$($script:nr).log"
    $p = Start-Process -FilePath $exe -ArgumentList "--verbose --rendering-driver d3d12 --rendering-method mobile --resolution 640x360 --log-file `"$log`" -- --paket `"$paket`" $mehr" -PassThru
    $null = $p.Handle; [pscustomobject]@{ P = $p; Log = $log; Nr = $script:nr }
}
function Warten($s, $muster, $sek = 90) { $u = [Diagnostics.Stopwatch]::StartNew(); while ($u.Elapsed.TotalSeconds -lt $sek -and -not $s.P.HasExited -and (Zeilen $s.Log) -notmatch $muster) { Start-Sleep -Milliseconds 100 } }
function Urteil($s, $was, $alte) {
    $t = Zeilen $s.Log; $treiber = [regex]::Match($t, 'Ton ([A-Za-z]+) [0-9]+').Groups[1].Value
    $w = @($t -split "\r?\n" | Where-Object { $_ -match 'WASAPI.*(fail|error)|falling back' }) -join ' | '
    $kan = [regex]::Match($t, 'WASAPI: nChannels = ([0-9]+)').Groups[1].Value
    if ($treiber -ne 'WASAPI' -or $w) { $script:funde += "$was, Start $($s.Nr): Treiber $treiber; $w" }
    $fremd = [TonTest]::Oeffnen(); $pegel = '{0:0.0000}' -f [TonTest]::Pegel(1500)
    "  Start $($s.Nr) ($was): alte Programme $alte, Treiber $treiber ($kan Kanaele), fremdes Programm $fremd, Pegel $pegel $w"
}
# schliessen; haengt = nach 8 s noch da
function Schliessen($s) {
    $s.P.Refresh(); $g = $s.P.CloseMainWindow(); $weg = $s.P.WaitForExit(8000)
    $wie = if ($weg) { 'beendet, Zahl ' + $s.P.ExitCode } else { 'HAENGT' }
    $ende = @((Zeilen $s.Log) -split "\r?\n" | Where-Object { $_ -match 'GODOTENDE|Ende \(' }) -join ' / '
    "  geschlossen: gesendet $g, $wie; $ende"
}
function Aufraeumen { Get-Process ArkadeWirt -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 1 }
function Dienst { $a = Get-CimInstance Win32_Process -Filter "Name='audiodg.exe'"; "  Audiosrv $((Get-Service Audiosrv).Status), audiodg PID $($a.ProcessId -join ',')" }

"Windows $([Environment]::OSVersion.Version), Kerne $env:NUMBER_OF_PROCESSORS"; Dienst
"  ohne Spiel: fremdes Programm $([TonTest]::Oeffnen()), Pegel $([TonTest]::Pegel(500))"

'=== 1. wie Nico: starten, kurz danach schliessen, Haenger laufen lassen, sofort wieder starten'
$pausen = 0, 200, 500, 1000, 2000, 3000
foreach ($i in 0..($Laeufe - 1)) {
    $alte = Wirte; $s = Starten; Warten $s 'WIRT Paket Bereit: geprueft'; Start-Sleep -Milliseconds $pausen[$i % $pausen.Count]
    Schliessen $s; Urteil $s "natuerlich, $($pausen[$i % $pausen.Count]) ms" $alte
}
"  haengen geblieben: $(Wirte) von $Laeufe"; Dienst

'=== 2. sicher haengend (Blocker der Ende-Probe, Schlange nicht geleert): vier Stueck stehen lassen, dann drei normale Starts'
foreach ($i in 1..4) { $s = Starten '--ende-blocker --ende-ohne-leeren'; Warten $s 'Bilder/s'; Schliessen $s }
"  haengen: $(Wirte)"
foreach ($i in 1..3) { $alte = Wirte; $s = Starten; Warten $s 'Bilder/s'; Urteil $s 'neben Haengern' $alte; $null = Schliessen $s }

'=== 3. Haenger hart beenden (Task-Manager) und sofort neu starten'
Aufraeumen
foreach ($i in 1..6) {
    $s = Starten '--ende-blocker --ende-ohne-leeren'; Warten $s 'Bilder/s'; $s.P.Refresh(); $null = $s.P.CloseMainWindow(); Start-Sleep 2
    $s.P.Refresh(); if (-not $s.P.HasExited) { Stop-Process -Id $s.P.Id -Force }
    $n = Starten; Warten $n 'Bilder/s'; Urteil $n 'nach hartem Beenden' (Wirte); Stop-Process -Id $n.P.Id -Force
}
Aufraeumen

'=== 4. was Windows meldet, wenn der Tondienst selbst gestoert ist (Vergleich der Fehlerzahl)'
$s = Starten; Warten $s 'Bilder/s'
Get-Process audiodg -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction Continue
$n = Starten; Warten $n 'Bilder/s'; Urteil $n 'audiodg beendet, altes Spiel laeuft' 1; Dienst; Aufraeumen
Stop-Service Audiosrv -Force -ErrorAction Continue
$n = Starten; Warten $n 'Bilder/s'; Urteil $n 'Audiosrv aus' 0; Aufraeumen
Start-Service Audiosrv; Start-Sleep 3
$n = Starten; Warten $n 'Bilder/s'; Urteil $n 'Audiosrv wieder an' 0; Aufraeumen

'=== Windows-Eintraege'
foreach ($f in @{LogName = 'Application'; Id = 1000, 1002; StartTime = (Get-Date).AddHours(-1) }, @{LogName = 'System'; ProviderName = 'Service Control Manager'; StartTime = (Get-Date).AddHours(-1) }) {
    Get-WinEvent -FilterHashtable $f -MaxEvents 100 -ErrorAction SilentlyContinue | Where-Object { $_.Message -match 'audio|ArkadeWirt' } | ForEach-Object { $m = $_.Message -replace '\s+', ' '; '  ' + $_.TimeCreated.ToString('HH:mm:ss') + ' ' + $_.Id + ' ' + $m.Substring(0, [Math]::Min(300, $m.Length)) }
}
"=== FUNDE ($($script:funde.Count))"; $script:funde
'=== Fehlermeldungen aller Starts (Absturz-Grund steht hier, nicht nur im Artefakt)'
foreach ($l in Get-ChildItem (Split-Path $exe) -Filter 'ton_*.log') {
    $z = @((Zeilen $l.FullName) -split "\r?\n" | Where-Object { $_ -match 'ERROR|Exception|Unhandled|SCRIPT|Handle|crash|Absturz' })
    if ($z) { "  $($l.Name):"; $z | Select-Object -First 25 | ForEach-Object { '    ' + $_ } }
}
'=== Ton-Meldungen des ersten Starts'
(Zeilen (Join-Path (Split-Path $exe) 'ton_1.log')) -split "`n" | Where-Object { $_ -match 'WASAPI' }
exit 0
