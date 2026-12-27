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
}
