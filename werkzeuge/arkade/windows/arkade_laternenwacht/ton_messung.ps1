# Ton-Messgeraet der Laternenwacht (Auftrag Chat 267 zu AR-29; Tonausfall ARK-102; seit ARK-124 rein lesend). Ruft "Spiel starten.bat" nur
# nach einem Tonausfall auf (Godot meldet "falling back to the dummy driver") und schreibt jede Zahl in protokoll\spiel_<Zahl>_ton.txt.
# ARK-124: Das Messgeraet oeffnet KEINEN Tonstrom mehr. Kein Initialize, kein InitializeSharedAudioStream, kein SetClientProperties,
# kein Start: genau diese Aufrufe erreichen den Geraetetreiber und sind der verdaechtige Weg. Uebrig bleiben nur Abfragen, die der
# Windows-Audiodienst aus seinen eigenen Angaben beantwortet (Geraeteliste und Zustand, Mischformat, Perioden); sie aendern nichts
# und legen keinen Strom am Treiber an.
# Aufruf: powershell -NoProfile -ExecutionPolicy Bypass -File ton_messung.ps1 -Log "<spiel_<Zahl>.log>"
param([string]$Log)
$ziel = $Log -replace '\.log$', '_ton.txt'
function Z($t) { Add-Content -Encoding UTF8 -LiteralPath $ziel -Value $t }
try {
Add-Type -TypeDefinition @'
using System; using System.Collections.Generic; using System.Runtime.InteropServices;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class AufzM { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAufzM {
  [PreserveSig] int EnumAudioEndpoints(int fluss, int zustand, out ISammlungM s); [PreserveSig] int GetDefaultAudioEndpoint(int fluss, int rolle, out IGeraetM g); }
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISammlungM {
  [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IGeraetM g); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGeraetM {
  [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
  [PreserveSig] int OpenPropertyStore(int a, out IntPtr p); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); [PreserveSig] int GetState(out int z); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IClientM {
  [PreserveSig] int Initialize(int art, int flags, long puffer, long periode, IntPtr format, IntPtr sitzung);
  [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n);
  [PreserveSig] int IsFormatSupported(int art, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long a, out long b); }
[ComImport, Guid("7ED4EE07-8E67-4CD4-8C1A-2B7A5987AD42"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IClient3M {
  [PreserveSig] int Initialize(int art, int flags, long puffer, long periode, IntPtr format, IntPtr sitzung);
  [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n);
  [PreserveSig] int IsFormatSupported(int art, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f);
  [PreserveSig] int GetDevicePeriod(out long a, out long b); [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset();
  [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid iid, out IntPtr p);
  [PreserveSig] int IsOffloadCapable(int k, out int ja); [PreserveSig] int SetClientProperties(IntPtr p); [PreserveSig] int GetBufferSizeLimits(IntPtr f, int ev, out long a, out long b);
  [PreserveSig] int GetSharedModeEnginePeriod(IntPtr f, out uint vorgabe, out uint grund, out uint min, out uint max);
  [PreserveSig] int GetCurrentSharedModeEnginePeriod(out IntPtr f, out uint p);
  [PreserveSig] int InitializeSharedAudioStream(int flags, uint periode, IntPtr f, IntPtr sitzung); }
public static class TonMessung {
  static string H(int hr) { return "0x" + hr.ToString("X8"); }
  static string Format(IntPtr f) {
    if (f == IntPtr.Zero) return "kein Format";
    string s = "Art " + Marshal.ReadInt16(f, 0).ToString("X4") + ", Kanaele " + Marshal.ReadInt16(f, 2) + ", Rate " + Marshal.ReadInt32(f, 4) + ", Bytes/s " + Marshal.ReadInt32(f, 8)
      + ", Block " + Marshal.ReadInt16(f, 12) + ", Bits " + Marshal.ReadInt16(f, 14) + ", Zusatz " + Marshal.ReadInt16(f, 16);
    if ((ushort)Marshal.ReadInt16(f, 0) == 0xFFFE && Marshal.ReadInt16(f, 16) >= 22) {
      byte[] g = new byte[16]; Marshal.Copy(f + 24, g, 0, 16);
      s += ", gueltige Bits " + Marshal.ReadInt16(f, 18) + ", Kanalmaske 0x" + Marshal.ReadInt32(f, 20).ToString("X") + ", Unterart " + new Guid(g); }
    return s; }
  static IGeraetM Standard(List<string> z) {
    IGeraetM g; int hr = ((IAufzM)new AufzM()).GetDefaultAudioEndpoint(0, 0, out g); z.Add("  Standardgeraet (Wiedergabe, Konsole): " + H(hr));
    if (hr != 0) return null; string id; g.GetId(out id); int st; g.GetState(out st); z.Add("    Kennung " + id + ", Zustand " + st); return g; }
  public static string[] Messen() {
    var z = new List<string>();
    try {
      var aufz = (IAufzM)new AufzM(); ISammlungM alle; int hr = aufz.EnumAudioEndpoints(0, 0xF, out alle); int n = 0; if (hr == 0) alle.GetCount(out n);
      z.Add("  Wiedergabegeraete (alle Zustaende): " + H(hr) + ", Anzahl " + n);
      for (int i = 0; i < n; i++) { IGeraetM g; alle.Item(i, out g); string id; g.GetId(out id); int st; g.GetState(out st); z.Add("    " + i + ": Zustand " + st + " (1 aktiv, 2 aus, 4 fehlt, 8 ausgesteckt), " + id); }
      foreach (int rolle in new[] { 1, 2 }) { IGeraetM g; hr = aufz.GetDefaultAudioEndpoint(0, rolle, out g); string id = ""; if (hr == 0) g.GetId(out id); z.Add("  Standard fuer Rolle " + rolle + " (1 Multimedia, 2 Kommunikation): " + H(hr) + " " + id); }
    } catch (Exception e) { z.Add("  Geraeteliste: " + e.GetType().Name + " " + e.Message); }
    try {
      z.Add("  Abfrage (IAudioClient3, nur lesend, kein Strom):");
      var g = Standard(z); if (g == null) return z.ToArray();
      var iid3 = typeof(IClient3M).GUID; object o3; int hr = g.Activate(ref iid3, 23, IntPtr.Zero, out o3); z.Add("    Activate " + H(hr));
      if (hr == 0) {
        try {
          var c3 = (IClient3M)o3; IntPtr f; hr = c3.GetMixFormat(out f); z.Add("    GetMixFormat " + H(hr) + ": " + (hr == 0 ? Format(f) : ""));
          if (hr == 0) {
            long a, b; int hp = c3.GetDevicePeriod(out a, out b); z.Add("    GetDevicePeriod " + H(hp) + ": Vorgabe " + a + ", kleinste " + b + " (100 ns)");
            uint v, gr, mi, ma; hr = c3.GetSharedModeEnginePeriod(f, out v, out gr, out mi, out ma);
            z.Add("    GetSharedModeEnginePeriod " + H(hr) + ": Vorgabe " + v + ", Grundschritt " + gr + ", kleinste " + mi + ", groesste " + ma + " (Bilder)");
            Marshal.FreeCoTaskMem(f);
          }
        } finally { Marshal.FinalReleaseComObject(o3); }
      }
    } catch (Exception e) { z.Add("    Abfrage: " + e.GetType().Name + " " + e.Message); }
    return z.ToArray(); }
}
'@
    Z ''
    Z ('=== ' + (Get-Date -Format 'dd.MM.yyyy HH:mm:ss.fff') + ' Ton-Messung nach Tonausfall (nur lesend, kein Tonstrom)')
    foreach ($zeile in [TonMessung]::Messen()) { Z $zeile }
    # Godots eigene Zeilen zum Ton aus dem Protokoll (mit --verbose auch, an welchem Schritt Godot scheiterte)
    $godot = @(Get-Content -LiteralPath $Log -ErrorAction SilentlyContinue | Where-Object { $_ -match 'WASAPI|audio driver|dummy driver|AudioDriver' })
    Z ('  Godot dazu (' + $godot.Count + ' Zeilen):')
    foreach ($zeile in $godot | Select-Object -First 40) { Z ('    ' + $zeile) }
} catch {
    Z ('  Ton-Messung selbst gescheitert: ' + $_.Exception.Message)
}
exit 0
