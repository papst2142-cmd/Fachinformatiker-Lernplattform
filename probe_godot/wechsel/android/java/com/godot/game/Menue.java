package com.godot.game;

import android.app.Activity;
import android.app.ActivityManager;
import android.content.Intent;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.Process;
import android.util.Log;
import android.view.Gravity;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.TextView;

import org.godotengine.godot.GodotActivity;

import java.io.File;
import java.io.FileOutputStream;
import java.nio.charset.StandardCharsets;
import java.io.ByteArrayOutputStream;
import java.io.FileInputStream;
import java.io.InputStream;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

/**
 * Wechselprobe (Weisung GP-03, Zielbild Nico: "ein Menue, mehrere Auswahlpunkte, die jeweils ein eigenes Spiel
 * starten"). Steht fuer das Menue der Lernplattform (Hauptprozess). "Spiel" startet die Activity Spiel (Unterklasse von GodotApp) im Prozess ":spiel".
 * Uebergabe: das Menue schreibt uebergabe.json (Lernstand-Auszug), das Spiel schreibt rueckgabe.json und ende.txt.
 * Ein Schreiber je Datei, nie gleichzeitig. Mit Intent-Zusatz "auto" (Zahl) laeuft der Wechsel n-mal von selbst
 * (CI-Emulator), Zeitmarken im Log unter dem Tag GPWECHSEL.
 */
public class Menue extends Activity {
    private static final String TAG = "GPWECHSEL";
    private final Handler handler = new Handler(Looper.getMainLooper());
    private TextView status;
    /**
     * Lauf 7/9: das Menue entsteht im Emulator manchmal zweimal (neue Activity im selben Prozess). Darum liegt der Stand der
     * automatischen Probe im Prozess (static) und verzoegerte Schritte gehen an das jeweils aktuelle Menue.
     */
    private static long klickMs = -1;
    private static int auto, runde;
    private static final List<String> zeilen = new ArrayList<>();
    private static boolean autoGestartet;
    private static String[] spielArgs;
    private static Menue aktuell;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        LinearLayout l = new LinearLayout(this);
        l.setOrientation(LinearLayout.VERTICAL);
        l.setGravity(Gravity.CENTER);
        l.setPadding(48, 48, 48, 48);
        TextView titel = new TextView(this);
        titel.setText("Lernplattform (Probe-Menue)");
        titel.setTextSize(26);
        l.addView(titel);
        Button lernen = new Button(this);
        lernen.setText("Lernen");
        lernen.setOnClickListener(v -> status.setText("Lernteil (nur Platzhalter in der Probe)"));
        l.addView(lernen);
        Button spiel = new Button(this);
        spiel.setText("Spiel");
        spiel.setOnClickListener(v -> spielStarten());
        l.addView(spiel);
        status = new TextView(this);
        status.setTextSize(14);
        l.addView(status);
        setContentView(l);
        aktuell = this;
        boolean neuAuto = !autoGestartet && getIntent().getIntExtra("auto", 0) > 0;
        if (neuAuto) {
            auto = getIntent().getIntExtra("auto", 0);
            String a = getIntent().getStringExtra("spiel_args");
            spielArgs = a == null ? null : a.split("\\|");
            autoGestartet = true;
        }
        Log.i(TAG, String.format(Locale.ROOT, "menue_start pid=%d prozess=%s auto=%d", Process.myPid(), prozessname(), neuAuto ? auto : 0));
        if (neuAuto) {
            handler.postDelayed(() -> aktuell.spielStarten(), 3000);
        }
    }

    private String prozessname() {
        int pid = Process.myPid();
        ActivityManager am = (ActivityManager) getSystemService(ACTIVITY_SERVICE);
        if (am != null && am.getRunningAppProcesses() != null) {
            for (ActivityManager.RunningAppProcessInfo i : am.getRunningAppProcesses()) {
                if (i.pid == pid) {
                    return i.processName;
                }
            }
        }
        return "?";
    }

    private void spielStarten() {
        try {
            File u = new File(getFilesDir(), "uebergabe.json");
            String text = String.format(Locale.ROOT,
                "{\"lernstand\":{\"punkte\":%d,\"runde\":%d},\"menue_pid\":%d}", 1200 + runde, runde, Process.myPid());
            File neu = new File(getFilesDir(), "uebergabe.json.neu");
            try (FileOutputStream o = new FileOutputStream(neu)) {
                o.write(text.getBytes(StandardCharsets.UTF_8));
            }
            if (!neu.renameTo(u)) {
                Log.e(TAG, "uebergabe_umbenennen_fehlgeschlagen");
            }
            new File(getFilesDir(), "rueckgabe.json").delete();
            new File(getFilesDir(), "ende.txt").delete();
        } catch (Exception e) {
            Log.e(TAG, "uebergabe_fehler " + e);
        }
        Intent i = new Intent(this, Spiel.class);
        if (auto > 0) {
            // GP-09: Emulator-Probe des Berichts gibt je Runde eigene Startzeilen mit ("a,b|c,d"), sonst Wechselprobe
            String[] p = spielArgs == null ? new String[] {"--wechselprobe"}
                : spielArgs[Math.min(runde, spielArgs.length - 1)].split(",");
            Log.i(TAG, "menue_spiel_args " + String.join(" ", p));
            i.putExtra(GodotActivity.getEXTRA_COMMAND_LINE_PARAMS(), p);
        }
        klickMs = System.currentTimeMillis();
        Log.i(TAG, "menue_klick ms=" + klickMs);
        startActivity(i);
    }

    @Override
    protected void onResume() {
        super.onResume();
        aktuell = this;
        if (klickMs < 0) {
            return;
        }
        long zurueckMs = System.currentTimeMillis();
        String rueck = lesen("rueckgabe.json");
        String ende = lesen("ende.txt").trim();
        String z = String.format(Locale.ROOT, "runde=%d klick_ms=%d zurueck_ms=%d ende_ms=%s rueckgabe=%s",
            runde + 1, klickMs, zurueckMs, ende.isEmpty() ? "-" : ende, rueck.isEmpty() ? "-" : rueck);
        Log.i(TAG, "menue_zurueck " + z);
        zeilen.add(z);
        status.setText("Zurueck im Menue, Runde " + (runde + 1) + "\n" + rueck);
        klickMs = -1;
        runde++;
        if (auto > 0 && runde < auto) {
            handler.postDelayed(() -> aktuell.spielStarten(), 2000);
        } else if (auto > 0) {
            Log.i(TAG, "menue_fertig runden=" + runde);
        }
    }

    private String lesen(String name) {
        try {
            File f = new File(getFilesDir(), name);
            if (!f.exists()) {
                return "";
            }
            ByteArrayOutputStream b = new ByteArrayOutputStream();
            try (InputStream in = new FileInputStream(f)) {
                byte[] puffer = new byte[4096];
                int n;
                while ((n = in.read(puffer)) > 0) {
                    b.write(puffer, 0, n);
                }
            }
            return new String(b.toByteArray(), StandardCharsets.UTF_8);
        } catch (Exception e) {
            return "FEHLER " + e;
        }
    }
}
