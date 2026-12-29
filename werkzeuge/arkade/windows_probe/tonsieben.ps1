# Weisung ARK-111: Nicos Tongeraet ist 7.1 Surround. Stellt das Ausgabeformat des (virtuellen) Tongeraets auf 7.1 (oder ein anderes Format)
# und laesst dann dieselbe Folge wie tonausfall.ps1 laufen. Dazu: Pegel je Kanal waehrend das Spiel klingt (ungueltige Werte = Fund).
# Aufruf (Windows PowerShell, Verwalter): tonsieben.ps1 -Ordner "<entpacktes Testprogramm>" [-Kanaele 8] [-Rate 48000] [-Laeufe 6]
param([string]$Ordner, [int]$Kanaele = 8, [int]$Rate = 48000, [int]$Laeufe = 6)
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Aufz7 { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAufz7 {
  [PreserveSig] int EnumAudioEndpoints(int f, int m, out IntPtr p); [PreserveSig] int GetDefaultAudioEndpoint(int f, int r, out IGeraet7 g); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGeraet7 {
  [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
  [PreserveSig] int OpenPropertyStore(int a, out IntPtr p); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IClient7 {
  [PreserveSig] int Initialize(int art, int flags, long puffer, long periode, IntPtr format, IntPtr sitzung);
  [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n);
  [PreserveSig] int IsFormatSupported(int art, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f); }
[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPegel7 {
  [PreserveSig] int GetPeakValue(out float p); [PreserveSig] int GetMeteringChannelCount(out uint n);
  [PreserveSig] int GetChannelsPeakValues(uint n, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] w); }
// wie die Systemsteuerung "Sound > Erweitert > Standardformat" (nicht dokumentierte Schnittstelle von Windows 7 bis 11)
[ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class Richtlinie7 { }
[ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IRichtlinie7 {
  [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string id, out IntPtr f);
  [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, int vorgabe, out IntPtr f);
  [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id);
  [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr geraet, IntPtr mischung); }
public static class Sieben {
  static IGeraet7 Geraet() { IGeraet7 g; int hr = ((IAufz7)new Aufz7()).GetDefaultAudioEndpoint(0, 0, out g); if (hr != 0) throw new Exception("Geraet 0x" + hr.ToString("X8")); return g; }
  static string Text(IntPtr f) { if (f == IntPtr.Zero) return "-"; int tag = (ushort)Marshal.ReadInt16(f, 0); int ch = Marshal.ReadInt16(f, 2); int rate = Marshal.ReadInt32(f, 4); int bits = Marshal.ReadInt16(f, 14);
    string mehr = ""; if (tag == 0xFFFE) { mehr = ", Maske 0x" + Marshal.ReadInt32(f, 20).ToString("X") + (Marshal.ReadByte(f, 24) == 3 ? ", Gleitkomma" : ", Ganzzahl"); }
    return ch + " Kanaele, " + rate + " Hz, " + bits + " Bit" + mehr; }
  static IntPtr Format(int ch, int rate, int bits, bool gleit) { IntPtr f = Marshal.AllocCoTaskMem(40); for (int i = 0; i < 40; i++) Marshal.WriteByte(f, i, 0);
    Marshal.WriteInt16(f, 0, unchecked((short)0xFFFE)); Marshal.WriteInt16(f, 2, (short)ch); Marshal.WriteInt32(f, 4, rate); Marshal.WriteInt32(f, 8, rate * ch * bits / 8);
    Marshal.WriteInt16(f, 12, (short)(ch * bits / 8)); Marshal.WriteInt16(f, 14, (short)bits); Marshal.WriteInt16(f, 16, 22); Marshal.WriteInt16(f, 18, (short)bits);
    int maske = ch == 8 ? 0x63F : ch == 6 ? 0x60F : ch == 2 ? 0x3 : (1 << ch) - 1; Marshal.WriteInt32(f, 20, maske);
    // Unterformat KSDATAFORMAT_SUBTYPE_PCM {00000001-...} bzw. IEEE_FLOAT {00000003-...}
    byte[] g = new Guid(gleit ? "00000003-0000-0010-8000-00aa00389b71" : "00000001-0000-0010-8000-00aa00389b71").ToByteArray(); Marshal.Copy(g, 0, f + 24, 16); return f; }
  public static string Id() { string id; Geraet().GetId(out id); return id; }
  public static string Lesen() { var p = (IRichtlinie7)new Richtlinie7(); IntPtr a, b; string id = Id();
    int h1 = p.GetDeviceFormat(id, 0, out a); int h2 = p.GetMixFormat(id, out b); return "Geraetformat " + (h1 == 0 ? Text(a) : "0x" + h1.ToString("X8")) + " | Mischformat " + (h2 == 0 ? Text(b) : "0x" + h2.ToString("X8")); }
  // kann der Treiber das Format wirklich (exklusiv gefragt)?
  public static string Kann(int ch, int rate) { var iid = typeof(IClient7).GUID; object o; int hr = Geraet().Activate(ref iid, 23, IntPtr.Zero, out o); if (hr != 0) return "Activate 0x" + hr.ToString("X8");
    IntPtr f = Format(ch, rate, 16, false), c; hr = ((IClient7)o).IsFormatSupported(1, f, out c); Marshal.FreeCoTaskMem(f); Marshal.FinalReleaseComObject(o); return "0x" + hr.ToString("X8"); }
  public static string Setzen(int ch, int rate) { var p = (IRichtlinie7)new Richtlinie7(); IntPtr g = Format(ch, rate, 16, false), m = Format(ch, rate, 32, true);
    int hr = p.SetDeviceFormat(Id(), g, m); Marshal.FreeCoTaskMem(g); Marshal.FreeCoTaskMem(m); return "0x" + hr.ToString("X8"); }
  // Pegel je Kanal ueber ms Millisekunden: hoechster Wert je Kanal, Zahl ungueltiger Werte (keine Zahl, unendlich, ueber 1)
  public static string Kanaele(int ms) { var iid = typeof(IPegel7).GUID; object o; if (Geraet().Activate(ref iid, 23, IntPtr.Zero, out o) != 0) return "kein Pegel"; var m = (IPegel7)o;
    uint n; m.GetMeteringChannelCount(out n); var h = new float[n]; int falsch = 0;
    for (int t = 0; t < ms; t += 20) { var w = new float[n]; m.GetChannelsPeakValues(n, w); for (int i = 0; i < n; i++) { if (float.IsNaN(w[i]) || float.IsInfinity(w[i]) || w[i] > 1.0001f) falsch++; else h[i] = Math.Max(h[i], w[i]); } System.Threading.Thread.Sleep(20); }
    var s = n + " Kanaele, hoechster Pegel"; for (int i = 0; i < n; i++) s += " " + h[i].ToString("0.000"); return s + ", ungueltige Werte " + falsch; }
}
'@
"=== Format $Kanaele Kanaele, $Rate Hz"
"  vorher: $([Sieben]::Lesen())"
"  Treiber kann es (exklusiv gefragt): $([Sieben]::Kann($Kanaele, $Rate))"
"  setzen: $([Sieben]::Setzen($Kanaele, $Rate))"
Start-Sleep 2
$jetzt = [Sieben]::Lesen(); "  nachher: $jetzt"
if ($jetzt -notmatch "Mischformat $Kanaele Kanaele, $Rate Hz") { 'FEHLER: Format liess sich nicht setzen, Probe ohne Aussage'; exit 1 }

'=== Spiel klingt: Pegel je Kanal (Start, dann 12 s)'
$exe = (Resolve-Path -LiteralPath "$Ordner\ArkadeWirt.exe").Path
$log = Join-Path (Split-Path $exe) 'ton_sieben.log'
$p = Start-Process -FilePath $exe -ArgumentList "--verbose --rendering-driver d3d12 --rendering-method mobile --resolution 640x360 --log-file `"$log`" -- --paket `"$(Join-Path (Split-Path $exe) 'paket')`"" -PassThru
$u = [Diagnostics.Stopwatch]::StartNew()
while ($u.Elapsed.TotalSeconds -lt 90 -and -not $p.HasExited) { $f = [IO.File]::Open($log, 'OpenOrCreate', 'Read', 'ReadWrite'); $t = (New-Object IO.StreamReader $f).ReadToEnd(); $f.Close(); if ($t -match 'Bilder/s') { break }; Start-Sleep -Milliseconds 200 }
"  $([Sieben]::Kanaele(12000))"
$p.Refresh(); $null = $p.CloseMainWindow(); if (-not $p.WaitForExit(8000)) { 'HAENGT'; Stop-Process -Id $p.Id -Force }
$f = [IO.File]::Open($log, 'Open', 'Read', 'ReadWrite'); $t = (New-Object IO.StreamReader $f).ReadToEnd(); $f.Close()
$t -split "\r?\n" | Where-Object { $_ -match 'WASAPI|Ton [A-Za-z]+ [0-9]+' }
"  nach dem Spiel: $([Sieben]::Lesen())"

# eigener Prozess: dieselben Windows-Klassen in zwei Add-Type-Bausteinen lassen sich in einem Prozess nicht ineinander umwandeln
powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'tonausfall.ps1') -Ordner $Ordner -Laeufe $Laeufe
$z = $LASTEXITCODE
"=== Format am Ende: $([Sieben]::Lesen())"
exit $z
