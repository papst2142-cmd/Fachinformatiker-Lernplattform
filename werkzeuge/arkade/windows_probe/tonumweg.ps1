# Weisung ARK-111: Godots Weg zum Ton nachgebaut. Nicos Protokoll zeigt "WASAPI: Initialize failed with error 0x80070006".
# Diese Meldung kommt in Godot 4.8 nur aus dem Ersatzweg: erst IAudioClient3 (wenig Verzoegerung), scheitert dort etwas, nimmt Godot
# ein zweites IAudioClient und ruft Initialize. Das erste bleibt dabei offen (wird nicht freigegeben). Hier: genau diese Folge,
# mit absichtlich ungueltiger Periode (Ersatzweg erzwungen) und zum Vergleich mit gueltiger. Optional vorher 7.1 einstellen.
# Aufruf (Windows PowerShell, Verwalter): tonumweg.ps1 [-Kanaele 2|6|8] [-Mal 50]
param([int]$Kanaele = 0, [int]$Mal = 50)
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class AufzU { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAufzU {
  [PreserveSig] int EnumAudioEndpoints(int f, int m, out IntPtr p); [PreserveSig] int GetDefaultAudioEndpoint(int f, int r, out IGeraetU g); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGeraetU {
  [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
  [PreserveSig] int OpenPropertyStore(int a, out IntPtr p); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IClientU {
  [PreserveSig] int Initialize(int art, int flags, long puffer, long periode, IntPtr format, IntPtr sitzung);
  [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n);
  [PreserveSig] int IsFormatSupported(int art, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f); }
// IAudioClient3 = IAudioClient (12) + IAudioClient2 (3) + eigene (3)
[ComImport, Guid("7ED4EE07-8E67-4CD4-8C1A-2B7A5987AD42"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IClient3U {
  [PreserveSig] int Initialize(int art, int flags, long puffer, long periode, IntPtr format, IntPtr sitzung);
  [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n);
  [PreserveSig] int IsFormatSupported(int art, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f);
  [PreserveSig] int GetDevicePeriod(out long a, out long b); [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset();
  [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid iid, out IntPtr p);
  [PreserveSig] int IsOffloadCapable(int k, out int ja); [PreserveSig] int SetClientProperties(IntPtr p); [PreserveSig] int GetBufferSizeLimits(IntPtr f, int ev, out long a, out long b);
  [PreserveSig] int GetSharedModeEnginePeriod(IntPtr f, out uint vorgabe, out uint grund, out uint min, out uint max);
  [PreserveSig] int GetCurrentSharedModeEnginePeriod(out IntPtr f, out uint p);
  [PreserveSig] int InitializeSharedAudioStream(int flags, uint periode, IntPtr f, IntPtr sitzung); }
[ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class RichtlinieU { }
[ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IRichtlinieU {
  [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string id, out IntPtr f);
  [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, int vorgabe, out IntPtr f);
  [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id);
  [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr geraet, IntPtr mischung); }
public static class Umweg {
  static IGeraetU Geraet() { IGeraetU g; int hr = ((IAufzU)new AufzU()).GetDefaultAudioEndpoint(0, 0, out g); if (hr != 0) throw new Exception("Geraet 0x" + hr.ToString("X8")); return g; }
  static string H(int hr) { return "0x" + hr.ToString("X8"); }
  static IntPtr Format(int ch, int rate, int bits, bool gleit) { IntPtr f = Marshal.AllocCoTaskMem(40); for (int i = 0; i < 40; i++) Marshal.WriteByte(f, i, 0);
    Marshal.WriteInt16(f, 0, unchecked((short)0xFFFE)); Marshal.WriteInt16(f, 2, (short)ch); Marshal.WriteInt32(f, 4, rate); Marshal.WriteInt32(f, 8, rate * ch * bits / 8);
    Marshal.WriteInt16(f, 12, (short)(ch * bits / 8)); Marshal.WriteInt16(f, 14, (short)bits); Marshal.WriteInt16(f, 16, 22); Marshal.WriteInt16(f, 18, (short)bits);
    Marshal.WriteInt32(f, 20, ch == 8 ? 0x63F : ch == 6 ? 0x60F : 0x3);
    byte[] g = new Guid(gleit ? "00000003-0000-0010-8000-00aa00389b71" : "00000001-0000-0010-8000-00aa00389b71").ToByteArray(); Marshal.Copy(g, 0, f + 24, 16); return f; }
  public static string Setzen(int ch) { string id; Geraet().GetId(out id); IntPtr a = Format(ch, 48000, 16, false), b = Format(ch, 48000, 32, true);
    int hr = ((IRichtlinieU)new RichtlinieU()).SetDeviceFormat(id, a, b); Marshal.FreeCoTaskMem(a); Marshal.FreeCoTaskMem(b); return H(hr); }
  public static object Offen;
  // wie Godot: IAudioClient3, SetClientProperties(GameEffects), GetMixFormat, GetSharedModeEnginePeriod, InitializeSharedAudioStream
  // scheitert = true: Periode 7 Bilder (ungueltig, erzwingt den Ersatzweg); danach IAudioClient + Initialize, das erste bleibt offen
  public static string Folge(bool scheitert, bool freigeben) {
    var g = Geraet(); var iid3 = typeof(IClient3U).GUID; object o3; int hr = g.Activate(ref iid3, 23, IntPtr.Zero, out o3); if (hr != 0) return "Activate3 " + H(hr);
    var c3 = (IClient3U)o3; IntPtr p = Marshal.AllocCoTaskMem(16); Marshal.WriteInt32(p, 0, 16); Marshal.WriteInt32(p, 4, 0); Marshal.WriteInt32(p, 8, 6); Marshal.WriteInt32(p, 12, 0);
    hr = c3.SetClientProperties(p); Marshal.FreeCoTaskMem(p); if (hr != 0) return "SetClientProperties " + H(hr);
    IntPtr f; hr = c3.GetMixFormat(out f); if (hr != 0) return "MixFormat " + H(hr); int ch = Marshal.ReadInt16(f, 2);
    uint v, gr, mi, ma; hr = c3.GetSharedModeEnginePeriod(f, out v, out gr, out mi, out ma); string s = ch + " Kanaele, Periode " + H(hr) + " " + v + "/" + gr + "/" + mi + "/" + ma;
    hr = c3.InitializeSharedAudioStream(0, scheitert ? 7u : v, f, IntPtr.Zero); s += ", InitializeSharedAudioStream " + H(hr);
    if (hr == 0) { Marshal.FreeCoTaskMem(f); Marshal.FinalReleaseComObject(o3); return s; }
    if (freigeben) Marshal.FinalReleaseComObject(o3); else Offen = o3;
    var iid = typeof(IClientU).GUID; object o; hr = g.Activate(ref iid, 23, IntPtr.Zero, out o); if (hr != 0) return s + ", Activate " + H(hr);
    hr = ((IClientU)o).Initialize(0, 0, 0, 0, f, IntPtr.Zero); Marshal.FreeCoTaskMem(f); Marshal.FinalReleaseComObject(o);
    if (Offen != null) { Marshal.FinalReleaseComObject(Offen); Offen = null; }
    return s + ", danach Initialize " + H(hr); }
}
'@
if ($Kanaele -gt 0) { "Format $Kanaele Kanaele setzen: $([Umweg]::Setzen($Kanaele))"; Start-Sleep 2 }
"gueltige Periode (Godots Normalfall): $([Umweg]::Folge($false, $false))"
"Ersatzweg wie Godot (erstes bleibt offen): $([Umweg]::Folge($true, $false))"
"Ersatzweg, erstes vorher freigegeben: $([Umweg]::Folge($true, $true))"
$zahl = @{}
foreach ($i in 1..$Mal) { $e = [Umweg]::Folge($true, $false) -replace '.*danach ', ''; $zahl[$e] = 1 + [int]$zahl[$e] }
"Ersatzweg $Mal Mal hintereinander: $(($zahl.GetEnumerator() | ForEach-Object { $_.Key + ' x' + $_.Value }) -join ', ')"
exit 0
