using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>VORSCHLAG ARK-45 (nur fuer die Spielbilder des Plans, nicht im Spiel): <c>--schau gebiet</c> stellt die drei neuen Gegner eines Gebiets neben das Boot.</summary>
public sealed partial class Meereswelt
{
    public string Schau { get; set; } = "";

    private void Dazu(string name, Vector3 ort, float drehZ = 0, float gross = 1f, Color? farbe = null) =>
        _scharen[name].Dazu(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(drehZ)).Scaled(Vector3.One * gross), ort), farbe ?? Colors.White);

    private void SchauZeigen(Regeln r)
    {
        if (Schau.Length == 0)
        {
            return;
        }
        var (bx, by) = (r.BootX, r.BootY);
        float K(float x) => _abschnitt.KabelHoehe(x);
        var t = _zeit;
        switch (Schau)
        {
            case "kueste":
                Dazu("g_muraenenfels", new Vector3(bx + 6.6f, K(bx + 6.6f) + 1.0f, 0.4f), 0, 1.4f);
                // Kopf vorn links vor der Hoehle, der Leib fuehrt schraeg hinein (Drehung um y wie das Felsrohr)
                _scharen["g_muraene"].Dazu(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(55f)).Rotated(Vector3.Back, Mathf.DegToRad(6f * Mathf.Sin(t * 3f))).Scaled(Vector3.One * 1.5f),
                    new Vector3(bx + 4.4f, K(bx + 6.6f) + 1.28f, 2.4f)), Colors.White);
                Dazu("g_kugelfisch", new Vector3(bx + 3.2f, by + 1.7f, 0.2f), 0, 1f + (0.03f * Mathf.Sin(t * 4f)));
                for (var i = 0; i < 7; i++)
                {
                    Dazu("g_barrakuda", new Vector3(bx + 8.5f + (i * 1.6f), by + 1.2f + (0.3f * Mathf.Sin((i * 0.9f) + t)), 0.5f - (i * 0.08f)), 0, 1.35f);
                }
                break;
            case "nordmeer":
                Dazu("g_robbe", new Vector3(bx + 3.3f, by + 0.5f, 0.3f), -8f, 1.35f);
                Dazu("g_hai", new Vector3(bx + 11.0f, by + 3.0f, 0.0f), 3f);
                Dazu("g_maehne", new Vector3(bx + 6.2f, K(bx + 6.2f) + 6.6f, -0.2f));
                break;
            case "feuer":
                Dazu("g_glutaal", new Vector3(bx + 3.6f, K(bx + 3.6f) + 1.1f, 0.6f), -40f, 1.6f);
                Dazu("g_eisenschnecke", new Vector3(bx + 6.8f, K(bx + 6.8f) + 0.1f, 0.7f), 6f, 1.4f);
                Dazu("g_spuckfisch", new Vector3(bx + 7.4f, by + 2.4f, 0.4f), -10f, 1.6f);
                for (var i = 0; i < 3; i++)
                {
                    var s = (i + 1) / 4f;
                    Dazu("g_glutblase", new Vector3(bx + 6.6f - (s * 5.0f), by + 2.4f + (Mathf.Sin(s * Mathf.Pi) * 1.4f) - (s * 1.6f), 0.2f));
                }
                break;
            case "abgrund":
                Dazu("g_viperfisch", new Vector3(bx + 3.4f, by + 0.15f, 0.4f), 4f, 1.4f);
                Dazu("g_schleimaal", new Vector3(bx + 5.6f, K(bx + 6.2f) + 0.45f, 1.0f), 0, 2.0f);
                for (var i = 0; i < 4; i++)
                {
                    Dazu("g_schleim", new Vector3(bx + 6.2f + (i * 0.5f), K(bx + 6.2f) + 0.9f + (i % 2 * 0.3f), 0.4f), 0, 0.28f + (i * 0.04f), new Color(1, 1, 1, 0.55f));
                }
                for (var i = 0; i < 18; i++)
                {
                    var y = by + 4.6f - (i * 0.38f);
                    Dazu("g_staatsglied", new Vector3(bx + 9.2f + (0.5f * Mathf.Sin((i * 0.5f) + (t * 0.6f))), y, 0.2f), 0, 1.3f);
                }
                break;
            case "hafen":
                Dazu("g_muell", new Vector3(bx + 3.8f, by + 1.5f, 0.6f), 8f, 2.0f);
                Dazu("g_muell", new Vector3(bx + 10.5f, K(bx + 10.5f) + 1.3f, -0.4f), -12f, 1.3f);
                Dazu("g_kormoran", new Vector3(bx + 5.6f, by + 2.6f, 0.4f), 55f, 2f);
                for (var i = 0; i < 6; i++)
                {
                    Dazu("g_blase", new Vector3(bx + 6.6f + (i * 0.3f), by + 3.9f + (i * 0.5f), 0.3f), 0, 1f + (i * 0.25f));
                }
                for (var i = 0; i < 5; i++)
                {
                    var x = bx + 6.6f + (i * 1.1f);
                    Dazu("g_wollkrabbe", new Vector3(x, K(x) + 0.05f, 0.6f), 0, 1.4f);
                }
                break;
        }
    }
}
