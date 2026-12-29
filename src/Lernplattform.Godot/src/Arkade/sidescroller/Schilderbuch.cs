using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Malt alle Hinweisschilder des Pakets einmal vor dem Spiel, fuer jedes Geraet. Danach wird nur noch das fertige Bild gewechselt: weder ein
/// Missionsstart noch ein Wechsel zwischen Tastatur, Controller und Finger kostet dann Zeichenaufrufe. Gemalt wird vom gemeinsamen
/// <see cref="ArkadeSchild"/>, das hier unsichtbar bleibt.
/// </summary>
public sealed partial class Schilderbuch : Node
{
    private const int JeBild = 2;
    private readonly Dictionary<(string Name, ArkadeGeraet.Art Art), Texture2D> _bilder = [];
    /// <summary>Nur Vorlagen fuers Malen, sie haengen nie im Baum. Darum gibt sie das Buch selbst frei, auch wenn mitten im Malen geschlossen wird.</summary>
    private readonly Dictionary<ArkadeGeraet.Art, ArkadeGeraet> _geraete = [];

    /// <summary>Muss im Baum haengen. Solange es malt, darf das Spiel nichts anderes zeigen (jedes Schild kostet einige Zeichenaufrufe).</summary>
    public async Task Malen(IReadOnlyDictionary<string, Schildtext> texte)
    {
        _geraete[ArkadeGeraet.Art.Tastatur] = new(false);
        _geraete[ArkadeGeraet.Art.Finger] = new(true);
        _geraete[ArkadeGeraet.Art.Controller] = new(false);
        _geraete[ArkadeGeraet.Art.Controller]._Input(new InputEventJoypadButton { Pressed = true });
        // ohne Tasten sieht ein Schild bei jedem Geraet gleich aus
        var offen = new Queue<(string Name, ArkadeGeraet.Art Art)>(texte.SelectMany(t => _geraete.Keys.Where(a => t.Value.Zeilen.Any(z => z.Aufgaben.Count > 0) || a == default).Select(a => (t.Key, a))));
        while (offen.Count > 0)
        {
            var malt = new List<((string Name, ArkadeGeraet.Art Art) Was, ArkadeSchild Schild)>();
            while (malt.Count < JeBild && offen.TryDequeue(out var was))
            {
                var schild = texte[was.Name].Schild(_geraete[was.Art], 1f);
                schild.Visible = false;
                AddChild(schild);
                malt.Add((was, schild));
            }
            while (malt.Any(m => Bild(m.Schild) is null))
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (!IsInsideTree())
                {
                    return;
                }
            }
            foreach (var (was, schild) in malt)
            {
                _bilder[was] = Bild(schild)!;
                schild.QueueFree();
            }
        }
        GeraeteFreigeben();
    }

    public override void _ExitTree() => GeraeteFreigeben();

    private void GeraeteFreigeben()
    {
        foreach (var g in _geraete.Values)
        {
            g.Free();
        }
        _geraete.Clear();
    }

    public Texture2D? Bild(string name, ArkadeGeraet.Art art) => _bilder.GetValueOrDefault((name, art)) ?? _bilder.GetValueOrDefault((name, default));

    /// <summary>Das fertige Bild mit Verkleinerungsstufen. Vorher zeigt das Schild noch sein Blatt, und das wird gleich freigegeben.</summary>
    private static ImageTexture? Bild(ArkadeSchild s) => ((StandardMaterial3D)s.GetNode<MeshInstance3D>("Bild").MaterialOverride).AlbedoTexture as ImageTexture;
}

/// <summary>Ein Schild aus <c>schilder.json</c>: zwei gleich grosse Zeilen und die Breite der Tafel.</summary>
public sealed record Schildtext(IReadOnlyList<ArkadeSchild.Zeile> Zeilen, float Breite)
{
    public ArkadeSchild Schild(ArkadeGeraet geraet, float unterkante) => new(geraet, Zeilen, Breite, unterkante);
}
