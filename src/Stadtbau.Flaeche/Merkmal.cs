namespace Stadtbau.Bausteine;

/// <summary>Was eine Aenderung eines Merkmals am Element ausloest.</summary>
[Flags]
public enum Wirkung
{
    Nichts = 0,
    Zeichnen = 1,
    Anordnen = 2,
    Messen = 4,

    /// <summary>Kinder uebernehmen den Wert, solange sie keinen eigenen haben (Schriftgroesse, Schriftfarbe).</summary>
    Erbt = 8,
}

/// <summary>Benannte Eigenschaft eines Elements, die sich an eine Ressource (Farbe, Schriftstufe) binden laesst.</summary>
public sealed class Merkmal(string name, object? vorgabe, Wirkung wirkung = Wirkung.Nichts)
{
    public string Name { get; } = name;
    public object? Vorgabe { get; } = vorgabe;
    public Wirkung Wirkung { get; } = wirkung;

    public override string ToString() => Name;
}

public sealed class MerkmalGeaendert(Objekt sender, Merkmal merkmal, object? alt, object? neu) : EventArgs
{
    public Objekt Sender { get; } = sender;
    public Merkmal Property { get; } = merkmal;
    public object? OldValue { get; } = alt;
    public object? NewValue { get; } = neu;
}

/// <summary>Verweis auf eine Ressource, auf Wunsch umgerechnet (Breite aus der Schriftgroesse).</summary>
public sealed record Ressource(string Schluessel, Func<object?, object?>? Umrechnen = null);

/// <summary>
/// Farben und Schriftgroessen des Programms. Ein Wechsel zaehlt nur den Stand hoch und meldet sich einmal; gebundene Merkmale
/// lesen ihren Wert beim naechsten Zugriff neu, kein Element muss dafuer angemeldet sein.
/// </summary>
public static class Ressourcen
{
    private static readonly Dictionary<string, object?> Werte = new(StringComparer.Ordinal);

    public static int Stand { get; private set; }

    public static event Action? Geaendert;

    public static object? Holen(string schluessel) => Werte.GetValueOrDefault(schluessel);

    public static void Setzen(IEnumerable<KeyValuePair<string, object?>> eintraege)
    {
        foreach (var (schluessel, wert) in eintraege)
        {
            Werte[schluessel] = wert;
        }
        Stand++;
        Geaendert?.Invoke();
    }

    public static void Setzen(string schluessel, object? wert) => Setzen([new(schluessel, wert)]);
}

/// <summary>Traeger von Merkmalen: eigener Wert oder Bindung, dann Stil, dann Erbe, dann Vorgabe.</summary>
public class Objekt
{
    private Dictionary<Merkmal, object?>? _werte;

    public event EventHandler<MerkmalGeaendert>? PropertyChanged;

    /// <summary>Wert aus dem Stil des Elements (Vorgabe je Art und Zustand); false = der Stil sagt nichts.</summary>
    protected virtual bool Stil(Merkmal merkmal, out object? wert)
    {
        wert = null;
        return false;
    }

    /// <summary>Woher ein erbendes Merkmal seinen Wert nimmt.</summary>
    protected virtual Objekt? Erblasser => null;

    public object? GetValue(Merkmal merkmal)
    {
        if (_werte is not null && _werte.TryGetValue(merkmal, out var wert))
        {
            return wert is Bindung b ? b.Wert() : wert;
        }
        if (Stil(merkmal, out var stil))
        {
            return stil;
        }
        return (merkmal.Wirkung & Wirkung.Erbt) != 0 && Erblasser is { } e ? e.GetValue(merkmal) : merkmal.Vorgabe;
    }

    protected T Wert<T>(Merkmal merkmal) => (T)GetValue(merkmal)!;

    public bool IsSet(Merkmal merkmal) => _werte?.ContainsKey(merkmal) == true;

    public void SetValue(Merkmal merkmal, object? wert) => Ablegen(merkmal, wert);

    public void ClearValue(Merkmal merkmal)
    {
        if (_werte is null || !_werte.ContainsKey(merkmal))
        {
            return;
        }
        var alt = GetValue(merkmal);
        _werte.Remove(merkmal);
        Melden(merkmal, alt);
    }

    /// <summary>Merkmal an eine Ressource binden; das Ergebnis beendet die Bindung.</summary>
    public IDisposable Bind(Merkmal merkmal, Ressource quelle)
    {
        var b = new Bindung(this, merkmal, quelle);
        Ablegen(merkmal, b);
        return b;
    }

    private void Ablegen(Merkmal merkmal, object? wert)
    {
        var alt = GetValue(merkmal);
        (_werte ??= [])[merkmal] = wert;
        Melden(merkmal, alt);
    }

    private void Melden(Merkmal merkmal, object? alt)
    {
        var neu = GetValue(merkmal);
        if (!Equals(alt, neu))
        {
            var e = new MerkmalGeaendert(this, merkmal, alt, neu);
            OnPropertyChanged(e);
            PropertyChanged?.Invoke(this, e);
        }
    }

    protected virtual void OnPropertyChanged(MerkmalGeaendert e)
    {
    }

    private sealed class Bindung(Objekt ziel, Merkmal merkmal, Ressource quelle) : IDisposable
    {
        private int _stand = -1;
        private object? _wert;

        public object? Wert()
        {
            if (_stand != Ressourcen.Stand)
            {
                var roh = Ressourcen.Holen(quelle.Schluessel);
                _wert = quelle.Umrechnen is { } u ? u(roh) : roh ?? merkmal.Vorgabe;
                _stand = Ressourcen.Stand;
            }
            return _wert;
        }

        public void Dispose()
        {
            if (ziel._werte is { } w && w.TryGetValue(merkmal, out var jetzt) && ReferenceEquals(jetzt, this))
            {
                ziel.ClearValue(merkmal);
            }
        }
    }
}
