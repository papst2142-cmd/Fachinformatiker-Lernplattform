// Eine Engine, Weisung EE-W35 Punkt 3 (Mac-Probe wie M1): Beobachter von aussen fuer werkzeuge/godot/velopack_probe_mac.sh.
// Unter macOS kann der Velopack-Haken im Godot-Programm (src/Start/VelopackHaken.cs) keine Fenster zaehlen (nur Windows) und
// sieht die Startargumente nur ueber .NET. Dieser Beobachter tastet darum alle <takt> ms das ganze System ab:
//   - jeder Prozess, dessen Programmpfad einen der Suchbegriffe enthaelt (proc_listallpids/proc_pidpath), mit Startzeit
//     (proc_bsdinfo) und Argumenten (sysctl KERN_PROCARGS2), auch wenn ihn Velopack oder der Installer startet;
//   - seine Fenster auf dem Bildschirm (CGWindowListCopyWindowInfo, nur onscreen, Breite und Hoehe > 0, Alpha > 0);
//   - als Anwendung (NSRunningApplication): Art (regular = Symbol im Dock, accessory, prohibited) und ob sie vorn ist.
// Ausgabe nur bei Aenderungen, je Zeile mit t=<ms seit 1970> (gleiche Uhr wie die Probe), stdout nach jeder Zeile geleert:
//   PROZESS neu t= pid= start= pfad= args=      PROZESS ende t= pid= dauer_ms=
//   FENSTER an t= pid= zahl= groesse=BxH ebene=  FENSTER aus t= pid= sichtbar_ms=
//   APP t= pid= art= vorn=
//   TAKT t= proben= mittel_ms= max_ms=  (alle 10 s und am Ende: wie dicht wirklich abgetastet wurde)
// Ende, sobald die Datei <stopp> existiert. Aufruf: fenster_mac <takt_ms> <stopp-datei> <suchbegriff> [<suchbegriff> ...]
import AppKit
import CoreGraphics
import Darwin
import Foundation

setvbuf(stdout, nil, _IOLBF, 0)
let argumente = CommandLine.arguments
guard argumente.count >= 4, let taktMs = Double(argumente[1]) else {
    FileHandle.standardError.write("Aufruf: fenster_mac <takt_ms> <stopp-datei> <suchbegriff> ...\n".data(using: .utf8)!)
    exit(2)
}
let stopp = argumente[2]
let begriffe = Array(argumente[3...])

func jetztMs() -> Int64 { Int64((Date().timeIntervalSince1970 * 1000).rounded()) }

func ausgabe(_ zeile: String) {
    print(zeile)
    fflush(stdout)
}

func pfad(_ pid: pid_t) -> String? {
    var puffer = [CChar](repeating: 0, count: 4096)
    let n = proc_pidpath(pid, &puffer, UInt32(puffer.count))
    return n > 0 ? String(cString: puffer) : nil
}

func startMs(_ pid: pid_t) -> Int64 {
    var info = proc_bsdinfo()
    let groesse = Int32(MemoryLayout<proc_bsdinfo>.size)
    guard proc_pidinfo(pid, PROC_PIDTBSDINFO, 0, &info, groesse) == groesse else { return -1 }
    return Int64(info.pbi_start_tvsec) * 1000 + Int64(info.pbi_start_tvusec) / 1000
}

func args(_ pid: pid_t) -> String {
    var mib: [Int32] = [CTL_KERN, KERN_PROCARGS2, pid]
    var groesse = 0
    guard sysctl(&mib, 3, nil, &groesse, nil, 0) == 0, groesse > 4 else { return "-" }
    var puffer = [UInt8](repeating: 0, count: groesse)
    guard sysctl(&mib, 3, &puffer, &groesse, nil, 0) == 0, groesse > 4 else { return "-" }
    var argc: Int32 = 0
    withUnsafeMutableBytes(of: &argc) { $0.copyBytes(from: puffer[0..<4]) }
    var i = 4
    while i < groesse && puffer[i] != 0 { i += 1 }   // Programmpfad
    while i < groesse && puffer[i] == 0 { i += 1 }
    var liste: [String] = []
    var anfang = i
    while i < groesse && liste.count < Int(argc) {
        if puffer[i] == 0 {
            liste.append(String(decoding: puffer[anfang..<i], as: UTF8.self))
            anfang = i + 1
        }
        i += 1
    }
    return liste.joined(separator: "|").replacingOccurrences(of: " ", with: "~")
}

func passende() -> [pid_t: String] {
    let anzahl = proc_listallpids(nil, 0)
    guard anzahl > 0 else { return [:] }
    var pids = [pid_t](repeating: 0, count: Int(anzahl) + 64)
    let n = proc_listallpids(&pids, Int32(pids.count * MemoryLayout<pid_t>.size))
    var ergebnis: [pid_t: String] = [:]
    for k in 0..<max(0, Int(n)) {
        let pid = pids[k]
        guard pid > 0, let p = pfad(pid) else { continue }
        if begriffe.contains(where: { p.contains($0) }) {
            ergebnis[pid] = p
        }
    }
    return ergebnis
}

struct Fensterlage { var zahl = 0; var breite = 0; var hoehe = 0; var ebene = 0 }

func fenster(fuer pids: Set<pid_t>) -> [pid_t: Fensterlage] {
    var lage: [pid_t: Fensterlage] = [:]
    guard !pids.isEmpty,
          let liste = CGWindowListCopyWindowInfo([.optionOnScreenOnly], kCGNullWindowID) as? [[String: Any]] else { return lage }
    for f in liste {
        guard let pidZahl = f[kCGWindowOwnerPID as String] as? Int, pids.contains(pid_t(pidZahl)) else { continue }
        let rahmen = f[kCGWindowBounds as String] as? [String: Any] ?? [:]
        let b = Int((rahmen["Width"] as? Double) ?? 0), h = Int((rahmen["Height"] as? Double) ?? 0)
        let alpha = (f[kCGWindowAlpha as String] as? Double) ?? 1
        let auf = (f[kCGWindowIsOnscreen as String] as? Bool) ?? true
        guard b > 0, h > 0, alpha > 0, auf else { continue }
        var l = lage[pid_t(pidZahl)] ?? Fensterlage()
        l.zahl += 1
        if b * h > l.breite * l.hoehe { l.breite = b; l.hoehe = h; l.ebene = (f[kCGWindowLayer as String] as? Int) ?? 0 }
        lage[pid_t(pidZahl)] = l
    }
    return lage
}

func appLage(_ pid: pid_t) -> String {
    guard let app = NSRunningApplication(processIdentifier: pid) else { return "art=keine vorn=0" }
    let art: String
    switch app.activationPolicy {
    case .regular: art = "regular"
    case .accessory: art = "accessory"
    case .prohibited: art = "prohibited"
    @unknown default: art = "unbekannt"
    }
    return "art=\(art) vorn=\(app.isActive ? 1 : 0)"
}

var bekannt: [pid_t: Int64] = [:]          // pid -> Startzeit
var fensterSeit: [pid_t: Int64] = [:]      // pid -> Beginn der Sichtbarkeit
var appZuletzt: [pid_t: String] = [:]
var proben = 0, summeAbstand: Int64 = 0, maxAbstand: Int64 = 0, letzte: Int64 = 0, letzterTakt = jetztMs()

func takt(_ t: Int64) {
    let mittel = proben > 1 ? Int((Double(summeAbstand) / Double(proben - 1)).rounded()) : 0
    ausgabe("TAKT t=\(t) proben=\(proben) mittel_ms=\(mittel) max_ms=\(maxAbstand)")
}

ausgabe("BEOBACHTER bereit t=\(jetztMs()) takt_ms=\(Int(taktMs)) begriffe=\(begriffe.joined(separator: ","))")
while !FileManager.default.fileExists(atPath: stopp) {
    let t = jetztMs()
    if letzte > 0 { let d = t - letzte; summeAbstand += d; maxAbstand = max(maxAbstand, d) }
    letzte = t
    proben += 1
    let jetzt = passende()
    for (pid, p) in jetzt where bekannt[pid] == nil {
        let s = startMs(pid)
        bekannt[pid] = s
        ausgabe("PROZESS neu t=\(t) pid=\(pid) start=\(s) pfad=\(p.replacingOccurrences(of: " ", with: "~")) args=\(args(pid))")
    }
    let lage = fenster(fuer: Set(jetzt.keys))
    for pid in jetzt.keys {
        let l = lage[pid] ?? Fensterlage()
        if l.zahl > 0, fensterSeit[pid] == nil {
            fensterSeit[pid] = t
            ausgabe("FENSTER an t=\(t) pid=\(pid) zahl=\(l.zahl) groesse=\(l.breite)x\(l.hoehe) ebene=\(l.ebene)")
        } else if l.zahl == 0, let seit = fensterSeit[pid] {
            fensterSeit[pid] = nil
            ausgabe("FENSTER aus t=\(t) pid=\(pid) sichtbar_ms=\(t - seit)")
        }
        let a = appLage(pid)
        if appZuletzt[pid] != a {
            appZuletzt[pid] = a
            ausgabe("APP t=\(t) pid=\(pid) \(a)")
        }
    }
    for (pid, s) in bekannt where jetzt[pid] == nil {
        if let seit = fensterSeit[pid] {
            ausgabe("FENSTER aus t=\(t) pid=\(pid) sichtbar_ms=\(t - seit)")
            fensterSeit[pid] = nil
        }
        ausgabe("PROZESS ende t=\(t) pid=\(pid) dauer_ms=\(s > 0 ? t - s : -1)")
        bekannt[pid] = nil
        appZuletzt[pid] = nil
    }
    if t - letzterTakt >= 10000 { takt(t); letzterTakt = t }
    // Run-Loop statt usleep, damit NSRunningApplication frische Werte bekommt. Lauf 52276867844: mit festen 50 ms Pause nach
    // jeder Probe lag der Abstand im Mittel bei 141 ms (die Probe selbst kostet Zeit); jetzt nur die Restzeit bis zum Takt
    let rest = max(5.0, taktMs - Double(jetztMs() - t))
    RunLoop.current.run(until: Date(timeIntervalSinceNow: rest / 1000))
}
takt(jetztMs())
ausgabe("BEOBACHTER ende t=\(jetztMs())")
