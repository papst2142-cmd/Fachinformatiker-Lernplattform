namespace Regeln;
public static class Spiel
{
    public static string Rechnen(int schritte) { long s = 0; for (int i = 0; i < schritte; i++) s += i % 7; return "C#-DLL aus dem Paket: Summe " + s; }
}
