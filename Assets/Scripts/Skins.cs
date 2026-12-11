using System.Collections.Generic;
using UnityEngine;

// Ball skins and coins, saved on the device.
public static class Skins
{
    public struct Skin
    {
        public string name;
        public Color color;
        public int price;
        public float metallic, smoothness;
        public Skin(string name, Color color, int price, float metallic = 0f, float smoothness = 0.5f)
        { this.name = name; this.color = color; this.price = price; this.metallic = metallic; this.smoothness = smoothness; }
    }

    // Change names, colours or prices here. The first skin is free and owned from the start.
    public static readonly Skin[] All =
    {
        new Skin("Sunny",     new Color(1f, 0.93f, 0f),      0),
        new Skin("Ruby",      new Color(0.9f, 0.1f, 0.2f),   50),
        new Skin("Ocean",     new Color(0.1f, 0.5f, 1f),     75),
        new Skin("Lime",      new Color(0.45f, 0.95f, 0.2f), 100),
        new Skin("Grape",     new Color(0.55f, 0.25f, 0.9f), 150),
        new Skin("Bubblegum", new Color(1f, 0.45f, 0.75f),   200),
        new Skin("Snow",      new Color(0.97f, 0.97f, 1f),   250, 0f, 0.8f),
        new Skin("Midnight",  new Color(0.12f, 0.12f, 0.18f),300, 0.3f, 0.85f),
        new Skin("Gold",      new Color(1f, 0.76f, 0.15f),   500, 0.85f, 0.85f),
    };

    const string CoinsKey = "Coins", SelectedKey = "Skin", OwnedKey = "SkinOwned_";

    public static int Coins => PlayerPrefs.GetInt(CoinsKey, 0);

    // Adds coins in memory; call Save() at the end of a run.
    public static void AddCoins(int amount) => PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, Coins + amount));
    public static void Save() => PlayerPrefs.Save();

    public static int Selected
    {
        get { int i = PlayerPrefs.GetInt(SelectedKey, 0); return i >= 0 && i < All.Length && IsOwned(i) ? i : 0; }
        private set { PlayerPrefs.SetInt(SelectedKey, value); PlayerPrefs.Save(); }
    }

    public static bool IsOwned(int i) => i == 0 || PlayerPrefs.GetInt(OwnedKey + i, 0) == 1;

    public static bool TryBuy(int i)
    {
        if (IsOwned(i)) return true;
        if (Coins < All[i].price) return false;
        PlayerPrefs.SetInt(CoinsKey, Coins - All[i].price);
        PlayerPrefs.SetInt(OwnedKey + i, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static bool Select(int i)
    {
        if (!IsOwned(i)) return false;
        Selected = i;
        return true;
    }

    // One material per skin, made once from the ball's own material and kept across scene loads.
    static readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
    static Material baseMaterial;

    public static void ApplyTo(Renderer ball)
    {
        if (!ball) return;
        if (!baseMaterial) baseMaterial = ball.sharedMaterial;
        int i = Selected;
        if (!materials.TryGetValue(i, out var m) || !m)
        {
            var s = All[i];
            m = new Material(baseMaterial) { name = "Skin " + s.name, color = s.color };
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", s.metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", s.smoothness);
            materials[i] = m;
        }
        ball.sharedMaterial = m;
    }
}
