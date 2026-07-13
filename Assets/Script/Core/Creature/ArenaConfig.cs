/// <summary>Arena karakter seçimleri (seçim ekranından arena sahnesine taşınır).</summary>
public static class ArenaConfig
{
    public static string P1 = "11-kirpi";
    public static string P2 = "05-akrep";
    public static bool P2IsBot = false;   // true = CPU'ya karşı (tek kişi)
    public static int ThemeIndex = -1;    // -1 = rastgele; 0..2 seçili tema
    public static bool Online = false;    // true = online (NetArena)
}
