using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Visual, sound and vibration feedback for bounces, smashes, cleared stacks and level complete.
// GameManager adds this component at runtime, so it needs no scene setup.
public class GameFeel : MonoBehaviour
{
    public static GameFeel Instance { get; private set; }

    [Header("Bounce")]
    public float squashAmount = 0.25f;
    public float squashTime = 0.12f;
    public float splashSize = 0.22f;
    public float splashLife = 1.2f;

    [Header("Breaking stacks")]
    public float debrisSpeed = 3.5f;
    public float debrisLife = 0.6f;

    [Header("Sound")]
    [Range(0f, 1f)] public float sfxVolume = 0.5f;

    const int SplashPool = 12;
    const int DebrisPool = 24;
    const int PopupPool = 4;

    class Piece { public Transform t; public MeshFilter mf; public MeshRenderer mr; public Vector3 vel, spin, scale; public float age = -1; }
    class Popup { public TMP_Text text; public RectTransform rt; public Vector2 start; public float age = -1; }

    readonly List<Piece> splashes = new List<Piece>();
    readonly List<Piece> debris = new List<Piece>();
    readonly List<Popup> popups = new List<Popup>();
    int nextSplash, nextDebris, nextPopup;

    Material splashMaterial;
    AudioSource sfx;
    AudioClip bounceClip, smashClip, winClip;
    Transform ball;
    Vector3 ballScale;
    Coroutine squash;

    void Awake() { Instance = this; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (splashMaterial) Destroy(splashMaterial);
        foreach (var c in new[] { bounceClip, smashClip, winClip }) if (c) Destroy(c);
    }

    public void Init(Player player, TMP_Text scoreText)
    {
        ball = player.transform;
        ballScale = ball.localScale;

        // Copy an existing material, so the shader is surely included in the build.
        var ballMat = player.GetComponent<Renderer>().sharedMaterial;
        splashMaterial = new Material(ballMat) { color = ballMat.color * 0.8f };

        var temp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        var discMesh = temp.GetComponent<MeshFilter>().sharedMesh;
        Destroy(temp);
        for (int i = 0; i < SplashPool; i++)
        {
            var p = NewPiece("Splash");
            p.mf.sharedMesh = discMesh;
            p.mr.sharedMaterial = splashMaterial;
            splashes.Add(p);
        }
        for (int i = 0; i < DebrisPool; i++) debris.Add(NewPiece("Debris"));

        if (scoreText)
        {
            for (int i = 0; i < PopupPool; i++)
            {
                var go = Instantiate(scoreText.gameObject, scoreText.transform.parent);
                go.name = "Popup";
                var p = new Popup { text = go.GetComponent<TMP_Text>(), rt = (RectTransform)go.transform };
                p.text.raycastTarget = false;
                p.text.fontSize = scoreText.fontSize * 0.7f;
                p.start = ((RectTransform)scoreText.transform).anchoredPosition + new Vector2(0f, -140f);
                go.SetActive(false);
                popups.Add(p);
            }
        }

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
        bounceClip = Tone("Bounce", 0.09f, 560f, 360f, 0f);
        smashClip = Tone("Smash", 0.2f, 220f, 90f, 0.6f);
        winClip = Arpeggio("Win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.11f);
    }

    Piece NewPiece(string name)
    {
        var go = new GameObject(name);
        go.SetActive(false);
        var p = new Piece { t = go.transform, mf = go.AddComponent<MeshFilter>(), mr = go.AddComponent<MeshRenderer>() };
        p.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        p.mr.receiveShadows = false;
        return p;
    }

    // ---------- events ----------

    public void OnBounce(Transform ballT, Vector3 contact, Transform slice)
    {
        if (squash != null) StopCoroutine(squash);
        squash = StartCoroutine(Squash());
        Splash(contact, slice);
        Play(bounceClip, Random.Range(0.95f, 1.08f));
        Haptics.Pulse(15);
    }

    public void OnSmash()
    {
        Play(smashClip, Random.Range(0.95f, 1.05f));
        ShowPopup("SMASH!", new Color(1f, 0.45f, 0.1f));
        Haptics.Pulse(40);
    }

    public void OnCombo(int multiplier)
    {
        ShowPopup("x" + multiplier + "  +" + (10 * multiplier), Color.white);
    }

    public void OnDeath() { Haptics.Strong(); }

    public void OnLevelComplete()
    {
        Play(winClip, 1f);
        Haptics.Pulse(60);
    }

    // Pieces of a cleared stack fly outward instead of vanishing.
    public void BreakStack(Stack stack)
    {
        if (!stack) return;
        // Splash marks belong to this stack; hide them before it is reused at the bottom.
        foreach (var s in splashes)
            if (s.age >= 0 && s.t.parent == stack.transform) Hide(s);

        Vector3 center = stack.transform.position;
        foreach (var slice in stack.StackElements)
        {
            if (!slice.activeInHierarchy) continue;
            var r = slice.GetComponent<MeshRenderer>();
            var f = slice.GetComponent<MeshFilter>();
            if (!r || !f) continue;
            var d = debris[nextDebris];
            nextDebris = (nextDebris + 1) % debris.Count;
            d.mf.sharedMesh = f.sharedMesh;
            d.mr.sharedMaterial = r.sharedMaterial;
            d.t.SetPositionAndRotation(slice.transform.position, slice.transform.rotation);
            d.scale = slice.transform.lossyScale;
            d.t.localScale = d.scale;
            Vector3 outward = r.bounds.center - center;
            outward.y = 0f;
            d.vel = outward.normalized * debrisSpeed + Vector3.up * 1.5f;
            d.spin = Random.insideUnitSphere * 360f;
            d.age = 0f;
            d.t.gameObject.SetActive(true);
        }
    }

    // ---------- pieces ----------

    void Splash(Vector3 contact, Transform slice)
    {
        if (!slice || splashes.Count == 0) return;
        var stack = slice.GetComponentInParent<Stack>();
        var s = splashes[nextSplash];
        nextSplash = (nextSplash + 1) % splashes.Count;
        s.t.SetParent(null, false);
        s.t.SetPositionAndRotation(contact + Vector3.up * 0.003f, Quaternion.identity);
        s.scale = new Vector3(splashSize, 0.002f, splashSize) * Random.Range(0.85f, 1.15f);
        s.t.localScale = s.scale;
        // Parent to the stack so the mark turns with the helix.
        if (stack) s.t.SetParent(stack.transform, true);
        s.age = 0f;
        s.t.gameObject.SetActive(true);
    }

    void Hide(Piece p)
    {
        p.age = -1f;
        p.t.gameObject.SetActive(false);
        p.t.SetParent(null, false);
    }

    void ShowPopup(string text, Color color)
    {
        if (popups.Count == 0) return;
        var p = popups[nextPopup];
        nextPopup = (nextPopup + 1) % popups.Count;
        p.text.text = text;
        p.text.color = color;
        p.rt.anchoredPosition = p.start;
        p.rt.localScale = Vector3.one;
        p.age = 0f;
        p.rt.gameObject.SetActive(true);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        foreach (var s in splashes)
        {
            if (s.age < 0) continue;
            s.age += dt;
            float shrinkStart = splashLife * 0.6f;
            if (s.age >= splashLife || !s.t.gameObject.activeInHierarchy) { Hide(s); continue; }
            if (s.age > shrinkStart)
            {
                float k = 1f - (s.age - shrinkStart) / (splashLife - shrinkStart);
                var parentScale = s.t.parent ? s.t.parent.lossyScale : Vector3.one;
                s.t.localScale = new Vector3(s.scale.x * k / parentScale.x, s.scale.y / parentScale.y, s.scale.z * k / parentScale.z);
            }
        }
        foreach (var d in debris)
        {
            if (d.age < 0) continue;
            d.age += dt;
            if (d.age >= debrisLife) { d.age = -1; d.t.gameObject.SetActive(false); continue; }
            d.vel.y -= 12f * dt;
            d.t.position += d.vel * dt;
            d.t.rotation *= Quaternion.Euler(d.spin * dt);
            d.t.localScale = d.scale * (1f - d.age / debrisLife);
        }
        foreach (var p in popups)
        {
            if (p.age < 0) continue;
            p.age += Time.unscaledDeltaTime;
            const float life = 0.7f;
            if (p.age >= life) { p.age = -1; p.rt.gameObject.SetActive(false); continue; }
            float t = p.age / life;
            p.rt.anchoredPosition = p.start + new Vector2(0f, 90f * Ease.OutCubic(t));
            p.rt.localScale = Vector3.one * (t < 0.2f ? Ease.OutBack(t / 0.2f) : 1f);
            var c = p.text.color; c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f; p.text.color = c;
        }
    }

    IEnumerator Squash()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / squashTime)
        {
            float a = squashAmount * (1f - t);
            ball.localScale = Vector3.Scale(ballScale, new Vector3(1f + a * 0.5f, 1f - a, 1f + a * 0.5f));
            yield return null;
        }
        ball.localScale = ballScale;
    }

    // Scales a panel in with a small overshoot.
    public void PopIn(Transform panel)
    {
        if (panel) StartCoroutine(PopInRoutine(panel));
    }

    IEnumerator PopInRoutine(Transform panel)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
        {
            panel.localScale = Vector3.one * Ease.OutBack(t);
            yield return null;
        }
        panel.localScale = Vector3.one;
    }

    // ---------- sound ----------

    void Play(AudioClip clip, float pitch)
    {
        if (!sfx || !clip) return;
        sfx.pitch = pitch;
        sfx.PlayOneShot(clip, sfxVolume);
    }

    // A short tone sliding from one pitch to another, with optional noise mixed in.
    static AudioClip Tone(string name, float seconds, float fromHz, float toHz, float noise)
    {
        const int rate = 44100;
        int n = Mathf.CeilToInt(seconds * rate);
        var data = new float[n];
        float phase = 0f;
        var rng = new System.Random(1);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            phase += 2f * Mathf.PI * Mathf.Lerp(fromHz, toHz, t) / rate;
            float env = Mathf.Exp(-5f * t) * Mathf.Min(1f, i / 200f);
            float s = Mathf.Sin(phase) * (1f - noise) + ((float)rng.NextDouble() * 2f - 1f) * noise;
            data[i] = s * env * 0.8f;
        }
        var clip = AudioClip.Create(name, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Arpeggio(string name, float[] notes, float noteSeconds)
    {
        const int rate = 44100;
        int per = Mathf.CeilToInt(noteSeconds * rate);
        var data = new float[per * notes.Length + rate / 4];
        for (int k = 0; k < notes.Length; k++)
        {
            for (int i = 0; i < per * 3 && k * per + i < data.Length; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Exp(-6f * t) * Mathf.Min(1f, i / 200f);
                data[k * per + i] += Mathf.Sin(2f * Mathf.PI * notes[k] * t) * env * 0.35f;
            }
        }
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}

public static class Ease
{
    public static float OutCubic(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t, 3f); }
    public static float OutBack(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
