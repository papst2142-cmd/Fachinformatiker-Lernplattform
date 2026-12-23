namespace Stadtbau.Messung;

/// <summary>Das Fenster des Werkzeugs, soweit der Start-Test es braucht; Godot setzt es um.</summary>
public interface IFenster
{
    /// <summary>Innenmass in Punkten der Oberflaeche.</summary>
    void GroesseSetzen(double breite, double hoehe);

    bool IstVollbild { get; }

    /// <summary>Das zuletzt gezeichnete Bild, ein Bildpunkt je Punkt der Oberflaeche.</summary>
    Color[] Bild(out int breite);

    void Beenden(int rueckgabe);
}
