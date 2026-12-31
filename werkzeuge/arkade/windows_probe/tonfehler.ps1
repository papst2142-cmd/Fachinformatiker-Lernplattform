# Weisung ARK-111: sucht ohne jedes Spiel, welche Stoerung in Windows die Fehlerzahl 0x80070006 aus Nicos Protokoll (IAudioClient.Initialize) erzeugt.
# Ein Pruefer oeffnet den Ton Schritt fuer Schritt wie Godot (Geraet, Activate, MixFormat, Initialize); die Stoerung kommt einmal genau zwischen
# Activate und Initialize (fester Fall) und einmal waehrend einer Schleife (zufaelliger Zeitpunkt). Ausgabe: Schritt, Fehlerzahl, Anzahl.
$ErrorActionPreference = 'Continue'
Add-Type -TypeDefinition @'
using System; using System.Collections.Generic; using System.Runtime.InteropServices; using System.Threading;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Aufzaehler { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAufzaehler {
  [PreserveSig] int EnumAudioEndpoints(int f, int m, out IntPtr p); [PreserveSig] int GetDefaultAudioEndpoint(int f, int r, out IGeraet g); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGeraet {
  [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IClient {
  [PreserveSig] int Initialize(int art, int flags, long puffer, long periode, IntPtr format, IntPtr sitzung);
  [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n);
  [PreserveSig] int IsFormatSupported(int art, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f);
  [PreserveSig] int GetDevicePeriod(out long a, out long b); [PreserveSig] int Start(); }
public static class Schritt {
  // je Faden eigene Werte: die Schleife laeuft neben dem festen Fall
  [ThreadStatic] static object client; [ThreadStatic] static IntPtr format; static List<object> offen = new List<object>();
  static string X(string s, int hr) { return s + " 0x" + hr.ToString("X8"); }
  public static string Vor() { IGeraet g; int hr = ((IAufzaehler)new Aufzaehler()).GetDefaultAudioEndpoint(0, 0, out g); if (hr != 0) return X("Geraet", hr);
    var iid = typeof(IClient).GUID; hr = g.Activate(ref iid, 23, IntPtr.Zero, out client); if (hr != 0) return X("Activate", hr);
    hr = ((IClient)client).GetMixFormat(out format); return hr != 0 ? X("MixFormat", hr) : null; }
  public static string Nach(bool halten) { int hr = ((IClient)client).Initialize(0, 0, 0, 0, format, IntPtr.Zero); if (hr == 0 && halten) { ((IClient)client).Start(); offen.Add(client); }
    else Marshal.FinalReleaseComObject(client); Marshal.FreeCoTaskMem(format); return X("Initialize", hr); }
  public static string Ganz(bool halten) { return Vor() ?? Nach(halten); }
  public static void Loslassen() { foreach (var o in offen) Marshal.FinalReleaseComObject(o); offen.Clear(); }
  static volatile bool lauf; static Thread faden; static SortedDictionary<string, int> zahl;
  public static void Los() { zahl = new SortedDictionary<string, int>(); lauf = true; faden = new Thread(() => { while (lauf) { var e = Ganz(false); int n; zahl.TryGetValue(e, out n); zahl[e] = n + 1; } });
    faden.SetApartmentState(ApartmentState.MTA); faden.IsBackground = true; faden.Start(); }
  public static string Halt() { lauf = false; if (!faden.Join(30000)) return "SCHLEIFE HAENGT"; var t = new List<string>(); foreach (var p in zahl) t.Add(p.Key + " x" + p.Value); return string.Join(", ", t.ToArray()); }
}
'@
$kabel = @(Get-PnpDevice -PresentOnly | Where-Object { $_.FriendlyName -match 'VB-Audio|CABLE' })
$treiber = $kabel | Where-Object Class -eq 'MEDIA' | Select-Object -First 1
"Windows $([Environment]::OSVersion.Version)"; $kabel | ForEach-Object { "  $($_.Class) $($_.Status) $($_.FriendlyName)" }
"  ungestoert: $([Schritt]::Ganz($false))"
function Heil { Enable-PnpDevice -InstanceId $treiber.InstanceId -Confirm:$false; Start-Service AudioEndpointBuilder, Audiosrv
    foreach ($i in 1..40) { if ([Schritt]::Ganz($false) -eq 'Initialize 0x00000000') { return }; Start-Sleep -Milliseconds 500 }; '  ACHTUNG: Ton kommt nicht wieder' }
$faelle = [ordered]@{
    'audiodg hart beendet'        = { Get-Process audiodg -ErrorAction SilentlyContinue | Stop-Process -Force }
    'Audiosrv neu gestartet'      = { Restart-Service Audiosrv -Force }
    'Audiosrv angehalten'         = { Stop-Service Audiosrv -Force }
    'EndpointBuilder neu'         = { Restart-Service AudioEndpointBuilder -Force; Start-Service Audiosrv }
    'Geraet abgeschaltet'         = { Disable-PnpDevice -InstanceId $treiber.InstanceId -Confirm:$false }
}
'=== viele offene Stroeme in einem Programm'
$z = [ordered]@{}; foreach ($i in 1..600) { $e = [Schritt]::Ganz($true); if (-not $z.Contains($e)) { $z[$e] = "ab Strom $i" } }; $z.GetEnumerator() | ForEach-Object { "  $($_.Key) $($_.Value)" }
# neben 600 offenen Stroemen: ein Spiel, das hart endet, waehrend sie laufen
"  audiodg: $((Get-Process audiodg -ErrorAction SilentlyContinue | ForEach-Object { '{0} Handles, {1} MB' -f $_.HandleCount, [int]($_.WorkingSet64/1MB) }) -join '; ')"
[Schritt]::Loslassen(); "  danach: $([Schritt]::Ganz($false))"
foreach ($n in $faelle.Keys) {
    "=== $n"
    foreach ($i in 1..3) { $v = [Schritt]::Vor(); if ($v) { "  fest ${i}: vorher schon $v"; Heil; continue }
        & $faelle[$n]; "  fest ${i}: $([Schritt]::Nach($false)), gleich danach $([Schritt]::Ganz($false))"; Heil }
    if ($n -eq 'Geraet abgeschaltet') { continue } # Windows laesst schnelles Schalten hintereinander nicht zu
    [Schritt]::Los(); foreach ($i in 1..5) { Start-Sleep -Milliseconds 700; & $faelle[$n]; Start-Sleep -Milliseconds 300; Heil }; "  Schleife: $([Schritt]::Halt())"; Heil
}
exit 0
