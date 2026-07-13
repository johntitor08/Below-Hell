using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Tek bir hayvan formunun tasarim verisi (creatures.json'daki bir kayit).</summary>
[Serializable]
public class CreatureDef
{
    public string id;          // "06-kurbaga"
    public string name;        // "Kurbaga"
    public int tier;           // 1..4 (Kademe)
    public int ozCost;         // donusum maliyeti
    public int hp;
    public int damage;
    public int moveSpeed;      // 1-10 olcek, birim/sn olarak kullanilir
    public int jump;           // 0 = ucus
    public bool flight;
    public string[] abilities;
    public string role;
}

/// <summary>Oz (essence) ekonomisi kurallari (creatures.json > ozRules).</summary>
[Serializable]
public class OzRules
{
    public float voluntaryRevertRefund = 0.5f; // gonullu birakinca iade orani
    public float deathRefund = 0f;              // olunce iade
    public string fallbackForm = "sinek";       // bedava geri donus formu
    public int startingOzCap = 6;               // bolum basi Oz tasima limiti
}

[Serializable]
public class CreatureConfig
{
    public OzRules ozRules;
    public CreatureDef[] creatures;
}

/// <summary>
/// creatures.json'u Resources'tan yukleyen statik erisim noktasi.
/// CreatureDatabase.Get("06-kurbaga"), .Rules, .All ile kullan.
/// </summary>
public static class CreatureDatabase
{
    const string ResourcePath = "creatures"; // Assets/Resources/creatures.json

    static CreatureConfig _config;
    static Dictionary<string, CreatureDef> _byId;

    public static OzRules Rules { get { EnsureLoaded(); return _config.ozRules; } }
    public static IReadOnlyList<CreatureDef> All { get { EnsureLoaded(); return _config.creatures; } }

    public static CreatureDef Get(string id)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(id)) return null;
        if (_byId.TryGetValue(id, out var def)) return def;
        // fallbackForm gibi kisa anahtarlari cozer ("sinek" -> "01-sinek")
        foreach (var c in _config.creatures)
            if (c.id.EndsWith("-" + id, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.name, id, StringComparison.OrdinalIgnoreCase))
                return c;
        return null;
    }

    static void EnsureLoaded()
    {
        if (_config != null) return;

        var ta = Resources.Load<TextAsset>(ResourcePath);
        if (ta == null)
        {
            Debug.LogError($"CreatureDatabase: '{ResourcePath}' Resources icinde bulunamadi.");
            _config = new CreatureConfig { ozRules = new OzRules(), creatures = Array.Empty<CreatureDef>() };
            _byId = new Dictionary<string, CreatureDef>();
            return;
        }

        _config = JsonUtility.FromJson<CreatureConfig>(ta.text);
        _byId = new Dictionary<string, CreatureDef>();
        foreach (var c in _config.creatures) _byId[c.id] = c;
    }
}
