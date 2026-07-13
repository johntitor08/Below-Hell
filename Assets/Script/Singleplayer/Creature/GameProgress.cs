using UnityEngine;

/// <summary>
/// Bolumler arasi kalici ilerleme (sahne yuklemeleri boyunca yasar).
/// Oz tasima limiti ilerledikce artar (TASARIM.md: "bolum basi Oz tasima limiti artar").
/// Not: statik durum play-mode boyunca yasar; Reset ile sifirlanir.
/// </summary>
public static class GameProgress
{
    public static int LevelIndex = 0;
    public static int CarriedOz = -1;   // -1 = henuz baslatilmadi

    /// <summary>Bolume gore Oz tasima limiti: 6, 8, 10, ...</summary>
    public static int OzCapForLevel(int level) => 6 + level * 2;

    public static int CurrentOzCap => OzCapForLevel(LevelIndex);

    /// <summary>Bu bolume baslarken elde olan Oz (ilk bolumde dolu, sonra tasinan/clamp).</summary>
    public static int StartingOz =>
        CarriedOz < 0 ? CurrentOzCap : Mathf.Min(CarriedOz, CurrentOzCap);

    public static void CompleteLevel(int currentOz)
    {
        CarriedOz = currentOz;
        LevelIndex++;
    }

    public static void Reset()
    {
        LevelIndex = 0;
        CarriedOz = -1;
    }

    // ---------------- Kalici kayit (PlayerPrefs) ----------------
    const string KLevel = "creature_save_level";
    const string KOz = "creature_save_oz";
    const string KScene = "creature_save_scene";
    const string KHas = "creature_save_has";

    public static string SavedScene => PlayerPrefs.GetString(KScene, "");
    public static bool HasSave => PlayerPrefs.GetInt(KHas, 0) == 1 && !string.IsNullOrEmpty(SavedScene);

    /// <summary>Mevcut ilerlemeyi (bolum + tasinan Oz + sahne) diske yaz — devam noktasi.</summary>
    public static void Save(string scene)
    {
        PlayerPrefs.SetInt(KLevel, LevelIndex);
        PlayerPrefs.SetInt(KOz, CarriedOz);
        PlayerPrefs.SetString(KScene, scene);
        PlayerPrefs.SetInt(KHas, 1);
        PlayerPrefs.Save();
    }

    /// <summary>Kayitli ilerlemeyi statik duruma yukle. Dondurur: devam edilecek sahne.</summary>
    public static string LoadSave()
    {
        LevelIndex = PlayerPrefs.GetInt(KLevel, 0);
        CarriedOz = PlayerPrefs.GetInt(KOz, -1);
        return SavedScene;
    }

    public static void ClearSave()
    {
        PlayerPrefs.SetInt(KHas, 0);
        PlayerPrefs.Save();
    }
}
