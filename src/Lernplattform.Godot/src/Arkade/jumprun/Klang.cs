using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Toene aus <c>ton/&lt;name&gt;.ogg</c> des Pakets, Name = Ereignis in Kleinbuchstaben, dazu <see cref="Klopfen"/> und die Schleifen; fehlt eine Datei, bleibt es still.</summary>
internal sealed partial class Klang : Node
{
    /// <summary>Ping klopft in seiner Kiste.</summary>
    public const string Klopfen = "klopfen";

    /// <summary>Schleifen, die laufen, solange etwas dauert: Wind und der Strahl des Riesenauges.</summary>
    public const string Wind = "wind", Strahl = "strahldauer";

    private readonly Dictionary<string, AudioStreamPlayer> _toene = [];
    private readonly Dictionary<string, (AudioStreamPlayer Spieler, float Ist)> _schleifen = [];
    private readonly float _laut;

    public Klang()
    {
    }

    public Klang(string ordner, float laut, float musik)
    {
        _laut = laut;
        foreach (var name in (string[])[Wind, Strahl])
        {
            if (laut > 0 && ResourceLoader.Exists($"{ordner}/{name}.ogg") && Vorrat.Laden<AudioStream>($"{ordner}/{name}.ogg") is AudioStreamOggVorbis s)
            {
                s.Loop = true;
                var p = new AudioStreamPlayer { Stream = s };
                AddChild(p);
                _schleifen[name] = (p, 0);
            }
        }
        foreach (var was in Enum.GetNames<Was>().Select(w => w.ToLowerInvariant()).Append(Klopfen))
        {
            var pfad = $"{ordner}/{was}.ogg";
            if (laut > 0 && ResourceLoader.Exists(pfad))
            {
                var p = new AudioStreamPlayer { Stream = Vorrat.Laden<AudioStream>(pfad), VolumeDb = Mathf.LinearToDb(laut), MaxPolyphony = 4 };
                AddChild(p);
                _toene[was] = p;
            }
        }
        _ordner = ordner;
        if (musik > 0)
        {
            _musik = new AudioStreamPlayer { VolumeDb = Mathf.LinearToDb(musik * 0.5f) };
            AddChild(_musik);
        }
    }

    public override void _EnterTree() => GetTree().ProcessFrame += Schliessen;

    public override void _ExitTree() => GetTree().ProcessFrame -= Schliessen;

    /// <summary>
    /// Beim Schliessen nimmt <c>ArkadeEnde</c> jedem Spieler seinen Ton weg und wartet, bis er frei ist: dann haelt ihn auch der <see cref="Vorrat"/> nicht
    /// mehr. Haengt am Bild und nicht an <c>_Process</c>, damit es auch in der Pause gilt.
    /// </summary>
    private void Schliessen()
    {
        if (_toene.Values.FirstOrDefault() is { Stream: null } || _stueck.Length > 0 && _musik is { Stream: null })
        {
            Vorrat.ToeneHergeben();
        }
    }

    private readonly string _ordner = "";
    private readonly AudioStreamPlayer? _musik;
    private string _stueck = "";

    /// <summary>Musik <c>musik&lt;welt&gt;.ogg</c> spielen; laeuft sie schon, laeuft sie weiter. Leer = Stille.</summary>
    public void Musik(string welt)
    {
        var pfad = $"{_ordner}/musik{welt}.ogg";
        if (_musik is null || welt == _stueck)
        {
            return;
        }
        _stueck = welt;
        _musik.Stop();
        if (welt.Length > 0 && ResourceLoader.Exists(pfad) && Vorrat.Laden<AudioStream>(pfad) is AudioStreamOggVorbis m)
        {
            m.Loop = true;
            _musik.Stream = m;
            _musik.Play();
        }
    }

    public void Spielen(Was was) => Spielen(was.ToString().ToLowerInvariant());

    public void Spielen(string was)
    {
        if (_toene.TryGetValue(was, out var p))
        {
            p.Play();
        }
    }

    /// <summary>Schleife so laut stellen (0 bis 1); sie schwillt in einer Zehntelsekunde an und ab, damit nichts knackt, und haelt bei 0 an.</summary>
    public void Dauern(string name, float soll, float dt)
    {
        if (!_schleifen.TryGetValue(name, out var s))
        {
            return;
        }
        var ist = Mathf.MoveToward(s.Ist, soll, dt * 10);
        _schleifen[name] = (s.Spieler, ist);
        s.Spieler.VolumeDb = Mathf.LinearToDb(Math.Max(0.0001f, ist * _laut));
        if (ist > 0 != s.Spieler.Playing)
        {
            s.Spieler.Playing = ist > 0;
        }
    }
}
