package io.github.papst2142cmd.lernplattform;

import android.app.Activity;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.pm.PackageInfo;
import android.content.pm.PackageInstaller;
import android.content.pm.PackageManager;
import android.content.pm.Signature;
import android.content.pm.SigningInfo;
import android.net.ConnectivityManager;
import android.net.Network;
import android.net.NetworkCapabilities;
import android.net.Uri;
import android.os.Build;
import android.os.StatFs;
import android.provider.Settings;
import android.util.Log;
import android.graphics.Rect;
import android.view.DisplayCutout;
import android.view.View;
import android.view.WindowInsets;

import org.godotengine.godot.Godot;
import org.godotengine.godot.plugin.GodotPlugin;
import org.godotengine.godot.plugin.SignalInfo;
import org.godotengine.godot.plugin.UsedByGodot;

import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.security.MessageDigest;
import java.util.HashSet;
import java.util.List;
import java.util.Set;

/**
 * Eine Engine U6 (Weisung EE-W34): Update am Handy im Godot-Programm, wie HandyInstaller der bisherigen Android-App
 * (src/Lernplattform.Android/HandyInstaller.cs). Godot-Android-Plugin (v2), angemeldet im Manifest
 * (org.godotengine.plugin.v2.LernUpdate). Nur Geraetezugriffe: WLAN, Erlaubnis "Unbekannte Apps installieren", eigene Kennung und
 * Versionscode, Angaben einer geladenen APK (Kennung, Code, SHA-256 der Zertifikate) und das Installieren ueber eine
 * PackageInstaller-Sitzung. Pruefen, Laden und alle Texte macht der Kern (HandyQuelle, HandyPruefung) im .NET-Teil.
 * Ergebnis der Sitzung als Signal "ergebnis" (Status, Meldung), Rueckkehr in die App als Signal "zurueck".
 */
public class LernUpdate extends GodotPlugin {
    /** Aktion des Broadcasts mit dem Ergebnis (seit A 0.39.0 unveraendert). */
    public static final String AKTION = "io.github.papst2142cmd.lernplattform.UPDATE_ERGEBNIS";

    private BroadcastReceiver empfaenger;

    public LernUpdate(Godot godot) {
        super(godot);
    }

    @Override
    public String getPluginName() {
        return "LernUpdate";
    }

    @Override
    public Set<SignalInfo> getPluginSignals() {
        Set<SignalInfo> signale = new HashSet<>();
        signale.add(new SignalInfo("ergebnis", Integer.class, String.class));
        signale.add(new SignalInfo("zurueck"));
        return signale;
    }

    @Override
    public void onMainResume() {
        emitSignal("zurueck");
    }

    @Override
    public void onMainDestroy() {
        Activity a = getActivity();
        if (a != null && empfaenger != null) {
            try {
                a.unregisterReceiver(empfaenger);
            } catch (IllegalArgumentException e) {
                // schon abgemeldet
            }
            empfaenger = null;
        }
    }

    /** Zeile ins Android-Protokoll mit eigener Kennung (Proben der CI lesen sie mit logcat -s). */
    @UsedByGodot
    public void protokoll(String kennung, String text) {
        Log.i(kennung, text);
    }

    /** Ordner im App-Speicher fuer die geladene APK (wie HandyInstaller.LadeOrdner: Cache/update). */
    @UsedByGodot
    public String ladeOrdner() {
        Activity a = getActivity();
        return a == null ? "" : new File(a.getCacheDir(), "update").getAbsolutePath();
    }

    /** Freie Bytes im Ladeordner (legt ihn an). */
    @UsedByGodot
    public long freierSpeicher() {
        File ordner = new File(ladeOrdner());
        ordner.mkdirs();
        return new StatFs(ordner.getAbsolutePath()).getAvailableBytes();
    }

    /** 1 = WLAN oder Kabel, 0 = mobile Daten, -1 = unbekannt. */
    @UsedByGodot
    public int imWlan() {
        try {
            return wlan();
        } catch (RuntimeException e) {
            return -1;   // z. B. SecurityException ohne ACCESS_NETWORK_STATE: unbekannt, nie "mobil"
        }
    }

    private int wlan() {
        Activity a = getActivity();
        ConnectivityManager netz = a == null ? null : (ConnectivityManager) a.getSystemService(Context.CONNECTIVITY_SERVICE);
        Network aktiv = netz == null ? null : netz.getActiveNetwork();
        NetworkCapabilities art = aktiv == null ? null : netz.getNetworkCapabilities(aktiv);
        if (art == null) {
            return -1;
        }
        return art.hasTransport(NetworkCapabilities.TRANSPORT_WIFI) || art.hasTransport(NetworkCapabilities.TRANSPORT_ETHERNET) ? 1 : 0;
    }

    @UsedByGodot
    public boolean darfInstallieren() {
        Activity a = getActivity();
        return Build.VERSION.SDK_INT < 26 || (a != null && a.getPackageManager().canRequestPackageInstalls());
    }

    /** Oeffnet die Einstellung "Unbekannte Apps installieren"; die Antwort liest der .NET-Teil nach dem Signal "zurueck". */
    @UsedByGodot
    public void erlaubnisOeffnen() {
        Activity a = getActivity();
        if (a == null || Build.VERSION.SDK_INT < 26) {
            return;
        }
        a.startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + a.getPackageName())));
    }

    @UsedByGodot
    public String eigenesPaket() {
        Activity a = getActivity();
        return a == null ? "" : a.getPackageName();
    }

    @UsedByGodot
    public long eigenerVersionscode() {
        try {
            Activity a = getActivity();
            PackageInfo info = a.getPackageManager().getPackageInfo(a.getPackageName(), 0);
            return Build.VERSION.SDK_INT >= 28 ? info.getLongVersionCode() : info.versionCode;
        } catch (Exception e) {
            return -1;
        }
    }

    /** Angaben einer APK als Zeile "paket|versionscode|sha256,sha256"; leer = nicht lesbar (oder Android vor 9). */
    @UsedByGodot
    public String apkLesen(String pfad) {
        try {
            Activity a = getActivity();
            if (a == null || Build.VERSION.SDK_INT < 28) {
                return "";
            }
            PackageManager pm = a.getPackageManager();
            PackageInfo info = Build.VERSION.SDK_INT >= 33
                    ? pm.getPackageArchiveInfo(pfad, PackageManager.PackageInfoFlags.of(PackageManager.GET_SIGNING_CERTIFICATES))
                    : pm.getPackageArchiveInfo(pfad, PackageManager.GET_SIGNING_CERTIFICATES);
            if (info == null || info.packageName == null || info.signingInfo == null) {
                return "";
            }
            SigningInfo s = info.signingInfo;
            Signature[] zert = s.hasMultipleSigners() ? s.getApkContentsSigners() : s.getSigningCertificateHistory();
            StringBuilder liste = new StringBuilder();
            if (zert != null) {
                if (s.hasMultipleSigners()) {
                    for (Signature z : zert) {
                        if (liste.length() > 0) {
                            liste.append(',');
                        }
                        liste.append(sha256(z));
                    }
                } else if (zert.length > 0) {
                    // ohne Rotation genau ein Zertifikat; mit Rotation zaehlt nur das aktuelle (letzte)
                    liste.append(sha256(zert[zert.length - 1]));
                }
            }
            return info.packageName + "|" + info.getLongVersionCode() + "|" + liste;
        } catch (Exception e) {
            return "";
        }
    }

    private static String sha256(Signature z) throws Exception {
        byte[] h = MessageDigest.getInstance("SHA-256").digest(z.toByteArray());
        StringBuilder t = new StringBuilder();
        for (byte b : h) {
            t.append(String.format("%02x", b));
        }
        return t.toString();
    }

    /** Installiert die APK ueber eine PackageInstaller-Sitzung; leer = gestartet, sonst der Fehlertext (fuer das Protokoll). */
    @UsedByGodot
    public String installieren(String pfad, boolean ohneRueckfrage) {
        Activity a = getActivity();
        if (a == null) {
            return "keine Activity";
        }
        anmelden(a);
        PackageInstaller.Session sitzung = null;
        try {
            PackageInstaller installer = a.getPackageManager().getPackageInstaller();
            PackageInstaller.SessionParams angaben = new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
            angaben.setAppPackageName(a.getPackageName());
            long laenge = new File(pfad).length();
            angaben.setSize(laenge);
            if (Build.VERSION.SDK_INT >= 31) {
                angaben.setRequireUserAction(ohneRueckfrage ? PackageInstaller.SessionParams.USER_ACTION_NOT_REQUIRED
                        : PackageInstaller.SessionParams.USER_ACTION_REQUIRED);
            }
            int nummer = installer.createSession(angaben);
            sitzung = installer.openSession(nummer);
            try (OutputStream ziel = sitzung.openWrite("lernplattform.apk", 0, laenge); InputStream quelle = new FileInputStream(pfad)) {
                byte[] puffer = new byte[1 << 16];
                int n;
                while ((n = quelle.read(puffer)) > 0) {
                    ziel.write(puffer, 0, n);
                }
                sitzung.fsync(ziel);
            }
            Intent antwort = new Intent(AKTION).setPackage(a.getPackageName());
            int art = PendingIntent.FLAG_UPDATE_CURRENT | (Build.VERSION.SDK_INT >= 31 ? PendingIntent.FLAG_MUTABLE : 0);
            PendingIntent rueckweg = PendingIntent.getBroadcast(a, nummer, antwort, art);
            sitzung.commit(rueckweg.getIntentSender());
            sitzung.close();
            return "";
        } catch (Exception e) {
            if (sitzung != null) {
                sitzung.abandon();
            }
            return e.getClass().getSimpleName() + ": " + e.getMessage();
        }
    }

    private void anmelden(Activity a) {
        if (empfaenger != null) {
            return;
        }
        empfaenger = new BroadcastReceiver() {
            @Override
            public void onReceive(Context context, Intent intent) {
                if (intent == null) {
                    return;
                }
                int status = intent.getIntExtra(PackageInstaller.EXTRA_STATUS, PackageInstaller.STATUS_FAILURE);
                String meldung = intent.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE);
                if (status == PackageInstaller.STATUS_PENDING_USER_ACTION) {
                    // Android fragt selbst nach ("Aktualisieren?"): sein Fenster zeigen
                    Intent bestaetigen = Build.VERSION.SDK_INT >= 33
                            ? intent.getParcelableExtra(Intent.EXTRA_INTENT, Intent.class)
                            : intent.getParcelableExtra(Intent.EXTRA_INTENT);
                    if (bestaetigen != null) {
                        bestaetigen.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                        a.startActivity(bestaetigen);
                    }
                }
                emitSignal("ergebnis", status, meldung == null ? "" : meldung);
            }
        };
        IntentFilter filter = new IntentFilter(AKTION);
        if (Build.VERSION.SDK_INT >= 33) {
            a.registerReceiver(empfaenger, filter, Context.RECEIVER_NOT_EXPORTED);
        } else {
            a.registerReceiver(empfaenger, filter);
        }
    }

    /**
     * A 1.68.2 (Weisungen EE-W49/EE-W49a): Ausrichtung der Activity je Bereich, 1:1 wie die Activity der alten App
     * (MainActivity.cs, Vollbild.Geraet): -1 = SCREEN_ORIENTATION_UNSPECIFIED (Lernplattform am Handy, folgt dem Geraet),
     * 6 = SCREEN_ORIENTATION_SENSOR_LANDSCAPE (Spiel, Tablet). Godots eigenes ScreenSetOrientation kennt kein UNSPECIFIED
     * (SENSOR wird dort FULL_USER, SENSOR_LANDSCAPE wird USER_LANDSCAPE), darum direkt hier.
     */
    @UsedByGodot
    public void ausrichtung(int wert) {
        final Activity a = getActivity();
        if (a == null) {
            return;
        }
        a.runOnUiThread(() -> a.setRequestedOrientation(wert));
    }

    /**
     * A 1.68.3 (Weisung EE-W51 Fund 1): Fenster durchscheinend wie die alte App. Die Activity der alten App (Avalonia,
     * Resources/values-v31/styles.xml "MyTheme.Main") ist durchscheinend (windowIsTranslucent); Android haelt darum den Starter
     * (Launcher) dahinter sichtbar. Folgen, die man sieht: die Taskleiste des Tablets zeichnet keinen eigenen Grund (Launcher3
     * TaskbarLauncherStateController: im Launcher Hintergrund 0), man sieht die schwarze Navigationsfarbe des Fensters; der Streifen
     * neben der Kamera-Aussparung (quer) zeigt den Starter dahinter. Godots Weg (per_pixel_transparency/allowed) macht zusaetzlich
     * die Zeichenflaeche durchscheinend (PixelFormat.TRANSLUCENT, Mischen jedes Bildes), darum nur die Activity selbst
     * (Activity.setTranslucent, wie die alte App ab Android 12; das Thema bleibt deckend, die gewuenschte Ausrichtung gilt weiter). Im Spiel deckend
     * (die alte App startete das Spiel in einer eigenen deckenden Activity). Ergebnis als Zeile "LEISTEN ..." im Protokoll (godot).
     */
    /** Grund des Fensters fuer die Zeile LEISTEN (DecorView kann ihn in eine InsetDrawable huellen). */
    private static String grundText(android.graphics.drawable.Drawable d) {
        if (d instanceof android.graphics.drawable.InsetDrawable) {
            d = ((android.graphics.drawable.InsetDrawable) d).getDrawable();
        }
        if (d == null) {
            return "null";
        }
        if (d instanceof LeistenGrund) {
            return "leisten";
        }
        return d instanceof android.graphics.drawable.ColorDrawable && ((android.graphics.drawable.ColorDrawable) d).getAlpha() == 0
            ? "durchsichtig" : "gesetzt";
    }

    /**
     * A 1.68.3 (EE-W51 Fund 1): Fenstergrund wie die alte App (siehe durchscheinend): weiss (Ersatzgrund des alten Themas), darueber
     * schwarz die Flaechen der Status- und Navigationsleiste, je Seite aus den Einsaetzen des Fensters wie die Farb-Views des
     * DecorView (unten, quer auch links oder rechts). Wird bei jedem Neuzeichnen des DecorView gelesen (Drehung, Taskleiste).
     */
    private static final class LeistenGrund extends android.graphics.drawable.Drawable {
        private final View _decor;
        private final android.graphics.Paint _farbe = new android.graphics.Paint();

        LeistenGrund(View decor) {
            _decor = decor;
        }

        @Override
        public void draw(android.graphics.Canvas c) {
            Rect b = getBounds();
            _farbe.setColor(0xFFFFFFFF);
            c.drawRect(b, _farbe);
            WindowInsets e = _decor.getRootWindowInsets();
            if (e == null || Build.VERSION.SDK_INT < 30) {
                return;
            }
            android.graphics.Insets s = e.getInsets(WindowInsets.Type.statusBars());
            android.graphics.Insets n = e.getInsets(WindowInsets.Type.navigationBars());
            _farbe.setColor(0xFF000000);
            int oben = Math.max(s.top, n.top), unten = Math.max(s.bottom, n.bottom);
            int links = Math.max(s.left, n.left), rechts = Math.max(s.right, n.right);
            if (oben > 0) c.drawRect(b.left, b.top, b.right, b.top + oben, _farbe);
            if (unten > 0) c.drawRect(b.left, b.bottom - unten, b.right, b.bottom, _farbe);
            if (links > 0) c.drawRect(b.left, b.top, b.left + links, b.bottom, _farbe);
            if (rechts > 0) c.drawRect(b.right - rechts, b.top, b.right, b.bottom, _farbe);
        }

        @Override
        public void setAlpha(int alpha) {
        }

        @Override
        public void setColorFilter(android.graphics.ColorFilter filter) {
        }

        @Override
        public int getOpacity() {
            return android.graphics.PixelFormat.OPAQUE;
        }
    }

    private android.graphics.drawable.Drawable _hintergrund;
    private int _navigation;
    private int _status;
    private boolean _hintergrundGemerkt;

    @UsedByGodot
    public void durchscheinend(boolean an) {
        final Activity a = getActivity();
        if (a == null) {
            Log.i("godot", "LEISTEN durchscheinend=" + (an ? "ja" : "nein") + " fehlt=activity");
            return;
        }
        a.runOnUiThread(() -> {
            String ok = "sdk" + Build.VERSION.SDK_INT;
            // wie die alte App nur ab Android 12 (ihr Thema ist erst in values-v31 durchscheinend); setTranslucent gibt es ab 11
            android.view.Window w = a.getWindow();
            if (Build.VERSION.SDK_INT >= 31) {
                // A 1.68.3 (EE-W51, Lauf 52709745110 DIAG): NICHT setTranslucent. Damit wurde der Starter hinter der App sichtbar
                // (neu: Starter STARTED/visible, Taskleiste mLastSetBackgroundAlpha=1.0 = eigener heller Grund); bei der alten App ist
                // der Starter STOPPED und die Taskleiste ohne Grund (Alpha 0.0), man sieht das Schwarz darunter. Die Activity bleibt
                // darum deckend wie im Spiel; die Farben der alten App zeichnet allein der Fenstergrund (LeistenGrund).
                ok = "ja";
                // A 1.68.3 (EE-W51, Laeufe 52677209037/52688361355): setTranslucent allein reicht nicht. Die alte App ist vom
                // Start an durchscheinend (Fensterformat TRANSLUCENT, windowBackground @null) und hat von Theme.AppCompat deckend
                // schwarze Status- und Navigationsfarben. Godots Thema: Grund #000000, Format deckend, beide Farben durchsichtig.
                // Grund hier als durchsichtige Farbe, nicht null: bei null malt Android den Ersatzgrund des Themas
                // (windowBackgroundFallback, PhoneWindow.setBackgroundDrawable; gemessen #1A1B21 statt Starter). Im Spiel Godots Werte.
                if (w != null) {
                    if (an) {
                        if (!_hintergrundGemerkt) {
                            _hintergrund = w.getDecorView().getBackground();
                            _navigation = w.getNavigationBarColor();
                            _status = w.getStatusBarColor();
                            _hintergrundGemerkt = true;
                        }
                        // A 1.68.3 (EE-W51, Lauf 52702738235 DIAG): die alte App zeichnet die Leisten mit den Farb-Views des DecorView
                        // (statusBarBackground/navigationBarBackground, schwarz), den Rest ausserhalb des Inhalts (Streifen neben der
                        // Kamera-Aussparung) mit dem Ersatzgrund ihres Themas (gemessen #FFFFFF). Godot ersetzt die Einsatz-Behandlung des
                        // DecorView (Godot.enableEdgeToEdge: eigener OnApplyWindowInsetsListener, Rueckgabe CONSUMED, Polster am DecorView);
                        // der DecorView legt darum keine Farb-Views an (DIAG neu: keine), und die gepolsterte Flaeche zeigt den Fenstergrund.
                        // Darum zeichnet der Fenstergrund genau das, was alt dort liegt: Status- und Navigationsleiste schwarz, Rest weiss.
                        w.setBackgroundDrawable(new LeistenGrund(w.getDecorView()));
                        w.setNavigationBarColor(0xFF000000);
                        w.setStatusBarColor(0xFF000000);
                    } else if (_hintergrundGemerkt) {
                        w.setBackgroundDrawable(_hintergrund);
                        w.setNavigationBarColor(_navigation);
                        w.setStatusBarColor(_status);
                    }
                }
            }
            String farben = w == null ? "" : String.format(" navigation=#%08X status=#%08X hintergrund=%s format=%d", w.getNavigationBarColor(),
                w.getStatusBarColor(), grundText(w.getDecorView().getBackground()), w.getAttributes().format);
            Log.i("godot", "LEISTEN durchscheinend=" + (an ? "ja" : "nein") + " umgestellt=" + ok + farben);
        });
    }

    /**
     * A 1.69.1 (Fehler-Patch, Meldung EE-39a F5, Weisung P12-506): Rohwerte fuer "Geraet und Hardware" im Bericht, wie
     * GeraetZusatz.cs der alten App (Hersteller, Modell, Android, Chip, kleinste Breite, Bildschirm, Energie). Godot selbst liefert
     * nur Modell, Version und Chip (OS.get_model_name, get_version, get_processor_name), nicht Hersteller, kleinste Breite in dp,
     * Waerme und Akku. Nie Geraetename, Seriennummer oder eine Kennung. Zeilen "schluessel=wert", unbekannt = leer.
     */
    @UsedByGodot
    public String geraet() {
        StringBuilder b = new StringBuilder();
        zeile(b, "hersteller", Build.MANUFACTURER);
        zeile(b, "modell", Build.MODEL);
        zeile(b, "release", Build.VERSION.RELEASE);
        zeile(b, "api", String.valueOf(Build.VERSION.SDK_INT));
        if (Build.VERSION.SDK_INT >= 31) {
            zeile(b, "soc_hersteller", Build.SOC_MANUFACTURER);
            zeile(b, "soc_modell", Build.SOC_MODEL);
        }
        zeile(b, "hardware", Build.HARDWARE);
        Activity a = getActivity();
        if (a != null) {
            try {
                android.content.res.Configuration c = a.getResources().getConfiguration();
                zeile(b, "sw_dp", String.valueOf(c.smallestScreenWidthDp));
                zeile(b, "schrift", String.valueOf(c.fontScale));
                zeile(b, "quer", c.orientation == android.content.res.Configuration.ORIENTATION_LANDSCAPE ? "ja" : "nein");
                zeile(b, "dpi", String.valueOf(a.getResources().getDisplayMetrics().densityDpi));
                if (Build.VERSION.SDK_INT >= 30 && a.getDisplay() != null) {
                    android.view.Display d = a.getDisplay();
                    android.view.Display.Mode m = d.getMode();
                    zeile(b, "breite", String.valueOf(m.getPhysicalWidth()));
                    zeile(b, "hoehe", String.valueOf(m.getPhysicalHeight()));
                    zeile(b, "hz", String.valueOf(d.getRefreshRate()));
                    float hoechstens = 0;
                    for (android.view.Display.Mode x : d.getSupportedModes()) {
                        hoechstens = Math.max(hoechstens, x.getRefreshRate());
                    }
                    zeile(b, "hz_max", String.valueOf(hoechstens));
                }
            } catch (RuntimeException e) {
                // unbekannt: der Bericht geht trotzdem
            }
            try {
                android.os.PowerManager p = (android.os.PowerManager) a.getSystemService(Context.POWER_SERVICE);
                if (p != null) {
                    zeile(b, "sparen", p.isPowerSaveMode() ? "ja" : "nein");
                    if (Build.VERSION.SDK_INT >= 29) {
                        zeile(b, "waerme", String.valueOf(p.getCurrentThermalStatus()));
                    }
                }
                android.os.BatteryManager k = (android.os.BatteryManager) a.getSystemService(Context.BATTERY_SERVICE);
                if (k != null) {
                    zeile(b, "akku", String.valueOf(k.getIntProperty(android.os.BatteryManager.BATTERY_PROPERTY_CAPACITY)));
                    zeile(b, "laedt", k.isCharging() ? "ja" : "nein");
                }
            } catch (RuntimeException e) {
                // unbekannt
            }
        }
        return b.toString();
    }

    private static void zeile(StringBuilder b, String schluessel, String wert) {
        b.append(schluessel).append('=').append(wert == null ? "" : wert.replace('\n', ' ')).append('\n');
    }

    /**
     * A 1.68.2 (EE-W49a Punkte 3/4): was Android gerade zeigt, in Bildpunkten des Bildschirms, fuer den Waechter "kein Text unter
     * Kamera-Aussparung oder Systemleisten": "gewuenscht=<RequestedOrientation> dreh=<0..3> bildschirm=0,0,b,h ansicht=x,y,b,h
     * (Godots Bildflaeche) leisten=links,oben,rechts,unten (nur sichtbare Leisten) status=ja|nein navigation=ja|nein
     * aussparung=x,y,b,h;..." (leer ohne Aussparung).
     */
    @UsedByGodot
    public String flaeche() {
        Activity a = getActivity();
        if (a == null || a.getWindow() == null) {
            return "fehlt=activity";
        }
        View dekor = a.getWindow().getDecorView();
        View inhalt = dekor.findViewById(android.R.id.content);
        if (inhalt == null) {
            return "fehlt=inhalt";
        }
        StringBuilder s = new StringBuilder();
        s.append("gewuenscht=").append(a.getRequestedOrientation());
        s.append(" dreh=").append(a.getWindowManager().getDefaultDisplay().getRotation());
        s.append(" bildschirm=0,0,").append(dekor.getWidth()).append(',').append(dekor.getHeight());
        int[] lage = new int[2];
        inhalt.getLocationOnScreen(lage);
        s.append(" ansicht=").append(lage[0]).append(',').append(lage[1]).append(',').append(inhalt.getWidth()).append(',').append(inhalt.getHeight());
        WindowInsets wi = dekor.getRootWindowInsets();
        if (wi == null) {
            return s.append(" fehlt=einsaetze").toString();
        }
        if (Build.VERSION.SDK_INT >= 30) {
            android.graphics.Insets l = wi.getInsets(WindowInsets.Type.systemBars());
            s.append(" leisten=").append(l.left).append(',').append(l.top).append(',').append(l.right).append(',').append(l.bottom);
            s.append(" status=").append(wi.isVisible(WindowInsets.Type.statusBars()) ? "ja" : "nein");
            s.append(" navigation=").append(wi.isVisible(WindowInsets.Type.navigationBars()) ? "ja" : "nein");
        }
        s.append(" aussparung=");
        if (Build.VERSION.SDK_INT >= 28) {
            DisplayCutout c = wi.getDisplayCutout();
            if (c != null) {
                List<Rect> rs = c.getBoundingRects();
                for (int i = 0; i < rs.size(); i++) {
                    Rect r = rs.get(i);
                    if (i > 0) {
                        s.append(';');
                    }
                    s.append(r.left).append(',').append(r.top).append(',').append(r.width()).append(',').append(r.height());
                }
            }
        }
        return s.toString();
    }
}
