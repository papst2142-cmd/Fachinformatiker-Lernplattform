using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Toene aus <c>ton/&lt;name&gt;.ogg</c> des Pakets, Name = Ereignis in Kleinbuchstaben; fehlt eine Datei, bleibt es still.</summary>
internal sealed partial class Klang : Node
{
    private readonly Dictionary<Was, AudioStreamPlayer> _toene = [];

    public Klang()
    {
    }

    public Klang(string ordner, float laut, float musik)
    {
        foreach (var was in Enum.GetValues<Was>())
        {
            var pfad = $"{ordner}/{was.ToString().ToLowerInvariant()}.ogg";
            if (laut > 0 && ResourceLoader.Exists(pfad))
            {
                var p = new AudioStreamPlayer { Stream = GD.Load<AudioStream>(pfad), VolumeDb = Mathf.LinearToDb(laut), MaxPolyphony = 4 };
                AddChild(p);
                _toene[was] = p;
            }
        }
        if (musik > 0 && ResourceLoader.Exists(ordner + "/musik.ogg") && GD.Load<AudioStream>(ordner + "/musik.ogg") is AudioStreamOggVorbis m)
        {
            m.Loop = true;
            AddChild(new AudioStreamPlayer { Stream = m, VolumeDb = Mathf.LinearToDb(musik * 0.5f), Autoplay = true });
        }
    }

    public void Spielen(Was was)
    {
        if (_toene.TryGetValue(was, out var p))
        {
            p.Play();
        }
    }
}
