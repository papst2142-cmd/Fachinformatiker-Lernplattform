using System.Collections.Concurrent;
using Godot;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L5, Sammelliste 550): Ansagen fuer den Bildschirmleser wie <c>Ansage.Sagen</c> der App. Die App
/// legt dafuer einen unsichtbaren Text mit „Live“-Einstellung „assertive“ an: ein Bildschirmleser (NVDA, TalkBack, VoiceOver, Orca)
/// liest jeden neuen Text sofort vor, ohne Bildschirmleser passiert nichts. Godot (ab 4.5, AccessKit) kann dasselbe:
/// <see cref="Control.AccessibilityLive"/> = <see cref="AccessibilityServer.AccessibilityLiveMode.Assertive"/> auf einem unsichtbaren Label.
/// Angesagt wird wie in der App: jeder neue Hinweis oben (ganz), Haltungs-Hinweise, Ich-Sicht an/aus und Blickrichtung, die Ansagen
/// beim freien Gehen („Hier geht es nicht weiter“, „Vor dir: …“), das Stadtteil-Schild, der Umbau-Hinweis, jeder Kurzhinweis und jedes Fenster (Titel und Text, <see cref="Lernplattform.GodotTeil.Vorlesen.Dialogtext"/>). Kein eigenes Vorlesen
/// mit Sprachausgabe (das macht die App auch nicht).
/// </summary>
public partial class Haupt
{
    private Label? _vorlesen;
    private StadtSpiel? _vorlesenSpiel;
    private readonly ConcurrentQueue<string> _vorlesenWarten = new();

    /// <summary>Zuletzt angesagter Text (Proben, wie <c>Ansage.Zuletzt</c>).</summary>
    internal string VorlesenZuletzt { get; private set; } = "";

    /// <summary>Wie oft angesagt wurde (Proben).</summary>
    internal int VorlesenMal { get; private set; }

    partial void HudVorlesen(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }
        if (_vorlesen is null)
        {
            // unsichtbar, aber im Baum der Bedienhilfe (Visible = false nimmt es heraus): ohne Groesse, ganz durchsichtig
            _vorlesen = new Label
            {
                Name = "Ansage",
                MouseFilter = Control.MouseFilterEnum.Ignore,
                ClipText = true,
                Size = Vector2.Zero,
                CustomMinimumSize = Vector2.Zero,
                SelfModulate = new Color(1f, 1f, 1f, 0f),
                AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Assertive,
            };
            // eigene Ebene: sagt auch, wenn noch keine Kopfzeile steht (Fenster und Kurzhinweise der Tafel, Figur-Anlage)
            var ebene = new CanvasLayer { Name = "AnsageEbene", Layer = 0 };
            AddChild(ebene);
            ebene.AddChild(_vorlesen);
        }
        // wie Ansage.Sagen: gleicher Text zweimal hintereinander wird wieder gelesen (der Text muss sich dafuer aendern)
        _vorlesen.Text = Lernplattform.GodotTeil.Vorlesen.Zeile(_vorlesen.Text, text);
        VorlesenZuletzt = text;
        VorlesenMal++;
        GD.Print("VORLESEN " + text);
    }

    /// <summary>Je Bild aus <see cref="HudTakt"/>: Ansagen des Kerns beim freien Gehen abonnieren und hier im Haupt-Strang sagen.</summary>
    private void VorlesenTakt(StadtSpiel spiel)
    {
        if (!ReferenceEquals(spiel, _vorlesenSpiel))
        {
            if (_vorlesenSpiel is { } alt)
            {
                alt.GehAnsage -= VorlesenMerken;
            }
            _vorlesenSpiel = spiel;
            spiel.GehAnsage += VorlesenMerken;
        }
        while (_vorlesenWarten.TryDequeue(out var text))
        {
            HudVorlesen(text);
        }
    }

    private void VorlesenMerken(string text) => _vorlesenWarten.Enqueue(text);
}
