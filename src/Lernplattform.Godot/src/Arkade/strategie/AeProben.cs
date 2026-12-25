using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

public sealed partial class AeProben : Node
{
    private readonly Aeterna _spiel;
    public AeProben(Aeterna spiel) => _spiel = spiel;
    public AeProben() : this(null!) { }
}
