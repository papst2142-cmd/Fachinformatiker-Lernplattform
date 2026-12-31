using Godot;

namespace Lichtleiter.Bau;

/// <summary>
/// Aufruf: <c>modelle.sh</c> daneben. Rechnet alle Modelle und Toene von „Lichtleiter“ neu und legt sie in die Paketquelle
/// (<c>arkade/arkade_lichtleiter/modelle</c> und <c>toene</c>). Das Paket selbst baut <c>werkzeuge/arkade/arkade.sh</c>.
/// </summary>
public partial class Bau : Node
{
    public override async void _Ready()
    {
        var a = OS.GetCmdlineUserArgs();
        try
        {
            if (a.Length > 1 && a[1] == "--anbauten-pruefen")
            {
                var funde = AnbauPruefung.Pruefen(a.Length > 2 && a[2] == "alt");
                GetTree().Quit(funde == 0 ? 0 : 2);
                return;
            }
            if (a.Length > 1)
            {
                await Fische.Umrechnen(this, a[1], (r, name) => Ablegen(a[0], r, "modelle", name));
            }
            else
            {
                Bauen(a[0]);
            }
            GetTree().Quit();
        }
        catch (Exception x)
        {
            GD.PrintErr("BAU_FEHLER " + x);
            GetTree().Quit(1);
        }
    }

    private static void Bauen(string ziel)
    {
        // Anbauten entstehen nur, wenn sie Dreiecke haben. Alte Dateien eines frueheren Stands bleiben sonst liegen, und ein leeres Netz
        // laesst das Spiel beim Einbauen haengen (Mausspieler vor Abschnitt 28): erst alle Anbauten weg, dann neu.
        var modelle = Path.Combine(ziel, "modelle");
        if (Directory.Exists(modelle))
        {
            foreach (var alt in Directory.GetFiles(modelle, "anbau_*.res"))
            {
                File.Delete(alt);
            }
        }
        foreach (var (name, netz) in Modelle.Alle())
        {
            if (netz.Dreiecke == 0)
            {
                throw new InvalidOperationException($"Modell {name} ist leer");
            }
            Ablegen(ziel, netz.Fertig(), "modelle", name);
            GD.Print($"Modell {name}: {netz.Dreiecke} Dreiecke");
        }
        foreach (var (name, ton) in Toene.Alle().Concat(Musik.Alle()))
        {
            Ablegen(ziel, ton, "toene", name);
        }
    }

    private static void Ablegen(string ziel, Resource r, string ordner, string name)
    {
        var d = Path.Combine(ziel, ordner, name + ".res");
        Directory.CreateDirectory(Path.GetDirectoryName(d)!);
        Pruefen(ResourceSaver.Save(r, d, ResourceSaver.SaverFlags.Compress), d);
    }

    private static void Pruefen(Error e, string was)
    {
        if (e != Error.Ok)
        {
            throw new IOException($"{was}: {e}");
        }
    }
}
