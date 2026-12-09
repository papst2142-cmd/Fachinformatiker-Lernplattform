using Lernplattform.Core.Suche;

namespace Lernplattform.GodotTeil.TafelModell;

/// <summary>Wege aus dem Spiel in den Lernteil (wie SpielWege der App); im Godot-Teil keine.</summary>
public sealed record SpielWege(Action<string?, string?> Karten, Action<SuchTreffer> Treffer);
