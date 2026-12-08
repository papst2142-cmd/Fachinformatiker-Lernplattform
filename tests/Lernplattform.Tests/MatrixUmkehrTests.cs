using System.Numerics;
using System.Security.Cryptography;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.54.0 (Weisung H-11, Lauf 1477): <see cref="MatrixUmkehr"/> rechnet auf jedem Prozessor bitgleich. Der feste Abdruck unten gilt
/// auf x64 (Windows, Linux, Intel-Mac) und auf ARM (Apple-Chip; nachgestellt mit ARM-Emulation); jeder CI-Job prueft ihn.
/// Gegenprobe: <see cref="Matrix4x4.Invert"/> gibt denselben Wert bis auf wenige Einheiten der letzten Stelle (darum der Fund).
/// </summary>
public sealed class MatrixUmkehrTests
{
    private const string Abdruck = "C6FA402C826DF975F795302826A375AE001AB1503C66FC58471F4BA87B33587F";

    /// <summary>Lagen wie die der Modelle: Groesse, Drehung um die Hochachse, Verschiebung (dazu einzelne schiefe).</summary>
    private static IEnumerable<Matrix4x4> Lagen()
    {
        for (var i = 0; i < 2000; i++)
        {
            var lage = Matrix4x4.CreateScale(1.1f + (i * 0.001f)) * Matrix4x4.CreateRotationY(0.37f * i)
                * Matrix4x4.CreateTranslation(22.7f + (i * 0.13f), 0.05f * (i % 7), 49f - (i * 0.07f));
            if (i % 5 == 0)
            {
                lage = Matrix4x4.CreateRotationX(0.01f * i) * lage;
            }
            yield return lage;
        }
    }

    private static string AbdruckVon(Func<Matrix4x4, Matrix4x4> umkehr)
    {
        using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> b = stackalloc byte[4];
        foreach (var lage in Lagen())
        {
            var u = umkehr(lage);
            foreach (var x in (ReadOnlySpan<float>)[u.M11, u.M12, u.M13, u.M14, u.M21, u.M22, u.M23, u.M24, u.M31, u.M32, u.M33, u.M34, u.M41, u.M42, u.M43, u.M44])
            {
                BitConverter.TryWriteBytes(b, BitConverter.SingleToInt32Bits(x));
                h.AppendData(b);
            }
        }
        return Convert.ToHexString(h.GetHashAndReset());
    }

    [Fact]
    public void Invertieren_AufJedemProzessorGleich_UndWieInvert()
    {
        var abdruck = AbdruckVon(l => MatrixUmkehr.Invertieren(l, out var u) ? u : throw new InvalidOperationException());
        Assert.True(abdruck == Abdruck, "Abdruck " + abdruck);
        var groesste = 0f;
        foreach (var lage in Lagen())
        {
            Assert.True(MatrixUmkehr.Invertieren(lage, out var u));
            Assert.True(Matrix4x4.Invert(lage, out var v));
            var eins = lage * u;
            Assert.True(MathF.Abs(eins.M11 - 1) < 1e-5f && MathF.Abs(eins.M41) < 1e-4f && MathF.Abs(eins.M43) < 1e-4f, "keine Umkehrmatrix");
            groesste = MathF.Max(groesste, MathF.Abs(u.M41 - v.M41) + MathF.Abs(u.M43 - v.M43) + MathF.Abs(u.M11 - v.M11));
        }
        Assert.True(groesste < 1e-4f, $"weicht von Matrix4x4.Invert ab: {groesste}");
        Assert.False(MatrixUmkehr.Invertieren(new Matrix4x4(), out var nan));
        Assert.True(float.IsNaN(nan.M11));
    }
}
