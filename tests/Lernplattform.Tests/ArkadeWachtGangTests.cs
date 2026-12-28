using System.Numerics;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>Gehen in acht Richtungen (Nico 28.12.2026): welche Bewegung wann und wie schnell. Die gezeichnete Figur prueft <c>--wacht-gangprobe</c>.</summary>
public sealed class ArkadeWachtGangTests
{
    private const float G = 1.12f;

    [Fact]
    public void JedeBewegung_LiegtInIhrerRichtung_UndLaeuftInIhremTempo()
    {
        foreach (var ring in new[] { WachtGang.Gehen, WachtGang.Joggen })
        {
            Assert.Equal(new[] { -135, -90, -45, 0, 45, 90, 135, 180 }, ring.Select(g => g.Grad).Order());
            foreach (var g in ring)
            {
                var (stelle, ab, joggt) = WachtGang.Mischung(g.Grad * MathF.PI / 180, g.Tempo * G, G);
                Assert.Equal(g.Name, WachtGang.Naechste(stelle));
                Assert.Equal(1f, ab, 0.01f);
                Assert.Equal(ReferenceEquals(ring, WachtGang.Joggen) ? 1 : 0, joggt, 0.01f);
                // links ist links
                Assert.Equal(MathF.Sign(MathF.Round(MathF.Sin(g.Grad * MathF.PI / 180), 3)), -MathF.Sign(MathF.Round(stelle.X, 3)));
            }
        }
    }

    /// <summary>Weder beim Drehen noch beim Schnellerwerden springt etwas: ein Grad oder zwei Zentimeter je Sekunde mehr verschieben die Mischung nur ein wenig.</summary>
    [Fact]
    public void Mischung_IstUeberallStetig()
    {
        for (var tempo = 0.3f; tempo < 5.6f; tempo += 0.02f)
        {
            for (var grad = -180; grad < 180; grad += 5)
            {
                var a = WachtGang.Mischung(grad * MathF.PI / 180, tempo, G);
                foreach (var b in new[] { WachtGang.Mischung((grad + 1) * MathF.PI / 180, tempo, G), WachtGang.Mischung(grad * MathF.PI / 180, tempo + 0.02f, G) })
                {
                    Assert.True(Vector2.Distance(a.Stelle, b.Stelle) < 0.08f, $"{grad} Grad, {tempo:0.00} m/s: {a.Stelle} neben {b.Stelle}");
                    Assert.True(MathF.Abs(a.Abspielen - b.Abspielen) < 0.15f, $"{grad} Grad, {tempo:0.00} m/s: {a.Abspielen} neben {b.Abspielen}");
                }
            }
        }
    }

    [Theory]
    [InlineData(80, "Turn90_L")]
    [InlineData(-80, "Turn90_R")]
    [InlineData(170, "Turn180_L")]
    [InlineData(-170, "Turn180_R")]
    public void Umdrehen_NimmtDieKuerzereSeite(float grad, string name) => Assert.Equal(name, WachtGang.Drehung(grad).Name);
}
