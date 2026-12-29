# Ton-Messgeraet der Laternenwacht (Auftrag Chat 267 zu AR-29, Frage 1 a; Tonausfall ARK-102). Ruft "Spiel starten.bat" nur nach einem
# Tonausfall auf (Godot meldet "falling back to the dummy driver"). Faehrt beide Wege nach, auf denen Godot 4.8 den Ton oeffnet, und schreibt
# jede Zahl in protokoll\spiel_<Zahl>_ton.txt. Nur lesend: kein Ton wird abgespielt (kein Start), kein Format und keine Einstellung von Windows
# wird geaendert; jeder geoeffnete Tonstrom wird sofort wieder freigegeben.
#   Weg 1 (Godots Normalfall): IAudioClient3, SetClientProperties (Spiele-Effekte), GetMixFormat, GetSharedModeEnginePeriod,
#          InitializeSharedAudioStream mit der Vorgabe-Periode.
#   Weg 2 (Godots Ersatzweg, wenn Weg 1 scheitert): ein zweites IAudioClient, Initialize im geteilten Betrieb; wie Godot mit dessen
#          Mischrate 44100 und RATEADJUST, wenn das Geraet anders laeuft, und zum Vergleich mit dem Format des Geraets ohne Zusatz.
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
  static IntPtr Kopie(IntPtr f) { int n = 18 + Marshal.ReadInt16(f, 16); IntPtr k = Marshal.AllocCoTaskMem(n); byte[] b = new byte[n]; Marshal.Copy(f, b, 0, n); Marshal.Copy(b, 0, k, n); return k; }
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
    object offen = null;
    try {
      z.Add("  Weg 1 (IAudioClient3, Godots Normalfall):");
      var g = Standard(z); if (g == null) return z.ToArray();
      var iid3 = typeof(IClient3M).GUID; object o3; int hr = g.Activate(ref iid3, 23, IntPtr.Zero, out o3); z.Add("    Activate " + H(hr));
      if (hr == 0) {
        var c3 = (IClient3M)o3; offen = o3;
        IntPtr p = Marshal.AllocCoTaskMem(16); Marshal.WriteInt32(p, 0, 16); Marshal.WriteInt32(p, 4, 0); Marshal.WriteInt32(p, 8, 6); Marshal.WriteInt32(p, 12, 0);
        hr = c3.SetClientProperties(p); Marshal.FreeCoTaskMem(p); z.Add("    SetClientProperties (Spiele-Effekte) " + H(hr));
        IntPtr f; hr = c3.GetMixFormat(out f); z.Add("    GetMixFormat " + H(hr) + ": " + (hr == 0 ? Format(f) : ""));
        if (hr == 0) {
          long a, b; int hp = c3.GetDevicePeriod(out a, out b); z.Add("    GetDevicePeriod " + H(hp) + ": Vorgabe " + a + ", kleinste " + b + " (100 ns)");
          uint v, gr, mi, ma; hr = c3.GetSharedModeEnginePeriod(f, out v, out gr, out mi, out ma);
          z.Add("    GetSharedModeEnginePeriod " + H(hr) + ": Vorgabe " + v + ", Grundschritt " + gr + ", kleinste " + mi + ", groesste " + ma + " (Bilder)");
          if (hr == 0) {
            hr = c3.InitializeSharedAudioStream(0, v, f, IntPtr.Zero); z.Add("    InitializeSharedAudioStream (Periode " + v + ") " + H(hr));
            if (hr == 0) { uint puf; int hb = c3.GetBufferSize(out puf); long lat; int hl = c3.GetStreamLatency(out lat); z.Add("    GetBufferSize " + H(hb) + ": " + puf + ", GetStreamLatency " + H(hl) + ": " + lat); }
          }
          Marshal.FreeCoTaskMem(f);
        }
      }
    } catch (Exception e) { z.Add("    Weg 1: " + e.GetType().Name + " " + e.Message); }
    try {
      // wie Godot: das erste bleibt offen, waehrend das zweite geoeffnet wird
      z.Add("  Weg 2 (IAudioClient, Godots Ersatzweg, Weg 1 noch offen):");
      var g = Standard(z); if (g == null) return z.ToArray();
      foreach (bool wieGodot in new[] { true, false }) {
        var iid = typeof(IClientM).GUID; object o; int hr = g.Activate(ref iid, 23, IntPtr.Zero, out o); z.Add("    " + (wieGodot ? "wie Godot (Mischrate 44100)" : "Format des Geraets, ohne Zusatz") + ": Activate " + H(hr));
        if (hr != 0) continue;
        var c = (IClientM)o; IntPtr f; hr = c.GetMixFormat(out f); z.Add("      GetMixFormat " + H(hr) + ": " + (hr == 0 ? Format(f) : ""));
        if (hr == 0) {
          IntPtr k = Kopie(f); int flags = 0;
          if (wieGodot && Marshal.ReadInt32(k, 4) != 44100) {
            flags = 0x00100000; Marshal.WriteInt32(k, 4, 44100); Marshal.WriteInt32(k, 8, 44100 * Marshal.ReadInt16(k, 2) * (Marshal.ReadInt16(k, 14) / 8)); }
          long a, b; int hp = c.GetDevicePeriod(out a, out b); z.Add("      GetDevicePeriod " + H(hp) + ": Vorgabe " + a + ", kleinste " + b + " (100 ns)");
          hr = c.Initialize(0, flags, 0, 0, k, IntPtr.Zero); z.Add("      Initialize (Zusatz 0x" + flags.ToString("X8") + ", " + Format(k) + ") " + H(hr));
          if (hr == 0) { uint puf; int hb = c.GetBufferSize(out puf); long lat; int hl = c.GetStreamLatency(out lat); z.Add("      GetBufferSize " + H(hb) + ": " + puf + ", GetStreamLatency " + H(hl) + ": " + lat); }
          Marshal.FreeCoTaskMem(k); Marshal.FreeCoTaskMem(f);
        }
        Marshal.FinalReleaseComObject(o);
      }
    } catch (Exception e) { z.Add("    Weg 2: " + e.GetType().Name + " " + e.Message); }
    finally { if (offen != null) Marshal.FinalReleaseComObject(offen); }
    return z.ToArray(); }
}
'@
    Z ''
    Z ('=== ' + (Get-Date -Format 'dd.MM.yyyy HH:mm:ss.fff') + ' Ton-Messung nach Tonausfall (nur lesend, beide Wege)')
    foreach ($zeile in [TonMessung]::Messen()) { Z $zeile }
    # Godots eigene Zeilen zum Ton aus dem Protokoll (mit --verbose auch, warum Weg 1 scheiterte)
    $godot = @(Get-Content -LiteralPath $Log -ErrorAction SilentlyContinue | Where-Object { $_ -match 'WASAPI|audio driver|dummy driver|AudioDriver' })
    Z ('  Godot dazu (' + $godot.Count + ' Zeilen):')
    foreach ($zeile in $godot | Select-Object -First 40) { Z ('    ' + $zeile) }
} catch {
    Z ('  Ton-Messung selbst gescheitert: ' + $_.Exception.Message)
}
exit 0
