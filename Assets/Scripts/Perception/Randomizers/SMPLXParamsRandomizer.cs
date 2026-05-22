using System;
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;
using UnityEngine.Perception.Randomization.Samplers;
using UnityEngine.Perception.Randomization.Scenarios;

[Serializable]
[AddRandomizerMenu("Perception/SMPLX Params Randomizer")]
public class SMPLXParamsRandomizer : Randomizer, IRandomizer
{
    HOIScenario hoiScenario;
    SMPLX sMPLX;

    UniformSampler uniformSampler;

    [Range(0, 1)]
    public float shirtProbability;

    public Texture2D skinMaskTexture;
    public Texture2D shirtMaskTexture;
    public Texture2D shirtSkinMaskTexture;

    // Skin
    private Texture2D originalBaseMap;
    private Texture2D modifiedBaseMap;
    Color[] originalBaseMapPixels;
    Color[] skinMaskPixels;
    Color[] albedoPixels;
    float[] std,
        mean;

    // Shirt
    private Texture2D modifiedShirtMap;
    Color[] originalShirtPixels;
    Color[] shirtMaskPixels;
    Color[] shirtSkinMaskPixels;
    Color[] shirtAlbedoPixels;

    Color[] shirtColors =
    {
        new Color(0.95f, 0.95f, 0.95f), // bianco
        new Color(0.10f, 0.10f, 0.10f), // nero
        new Color(0.20f, 0.35f, 0.65f), // blu navy
        new Color(0.70f, 0.15f, 0.15f), // rosso scuro
        new Color(0.20f, 0.55f, 0.30f), // verde bosco
        new Color(0.85f, 0.75f, 0.30f), // giallo ocra
        new Color(0.55f, 0.25f, 0.55f), // viola
        new Color(0.85f, 0.45f, 0.15f), // arancione
        new Color(0.40f, 0.65f, 0.75f), // azzurro
        new Color(0.60f, 0.60f, 0.60f), // grigio medio
        new Color(0.35f, 0.25f, 0.18f), // marrone
        new Color(0.75f, 0.55f, 0.65f), // rosa tenue
    };

    Color[] skinTones =
    {
        new Color(0.98f, 0.87f, 0.80f),
        new Color(0.95f, 0.82f, 0.72f),
        new Color(0.93f, 0.80f, 0.68f),
        new Color(0.90f, 0.76f, 0.64f),
        new Color(0.86f, 0.72f, 0.60f),
        new Color(0.82f, 0.67f, 0.56f),
        new Color(0.78f, 0.63f, 0.52f),
        new Color(0.74f, 0.58f, 0.48f),
        new Color(0.68f, 0.52f, 0.42f),
        new Color(0.60f, 0.45f, 0.36f),
        new Color(0.53f, 0.39f, 0.31f),
        new Color(0.45f, 0.33f, 0.26f),
        new Color(0.38f, 0.28f, 0.22f),
    };

    public bool ready { get; set; }

    protected override void OnAwake()
    {
        hoiScenario = (HOIScenario)ScenarioBase.activeScenario;
        sMPLX = hoiScenario.agentManager.sMPLX;
        uniformSampler = new UniformSampler();
        ready = false;
    }

    protected override void OnIterationStart()
    {
        uniformSampler.range = new FloatRange(-2.0f, 2.0f);
        for (int i = 0; i < SMPLX.NUM_BETAS; i++)
            sMPLX.betas[i] = uniformSampler.Sample();

        sMPLX.SetBetaShapes();
        hoiScenario.agentManager.InitHandGraspSystem();

        if (originalBaseMap == null)
            Init();

        uniformSampler.range = new FloatRange(0, 1);
        bool wearShirt = uniformSampler.Sample() < shirtProbability;

        if (wearShirt)
            ApplyShirtTintFromMask();
        else
            ApplySkinTintFromMask();

        ready = true;
    }

    void Init()
    {
        var renderer = hoiScenario.agentManager.GetComponentInChildren<SkinnedMeshRenderer>();
        if (renderer == null || skinMaskTexture == null)
            return;

        var mat = renderer.material;
        var baseMap = mat.GetTexture("_BaseColorMap") as Texture2D;
        if (baseMap == null)
            return;

        // ── Skin init ──────────────────────────────────────────────────
        originalBaseMap = baseMap;
        skinMaskPixels = skinMaskTexture.GetPixels();
        originalBaseMapPixels = originalBaseMap.GetPixels();
        albedoPixels = new Color[originalBaseMapPixels.Length];

        std = new float[3];
        mean = new float[3];

        int skinCount = 0;
        for (int i = 0; i < originalBaseMapPixels.Length; i++)
        {
            if (skinMaskPixels[i].r <= 0.5f)
                continue;
            Color p = originalBaseMapPixels[i];
            mean[0] += p.r;
            mean[1] += p.g;
            mean[2] += p.b;
            skinCount++;
        }
        if (skinCount > 0)
        {
            mean[0] /= skinCount;
            mean[1] /= skinCount;
            mean[2] /= skinCount;
        }

        for (int i = 0; i < originalBaseMapPixels.Length; i++)
        {
            if (skinMaskPixels[i].r <= 0.5f)
                continue;
            Color p = originalBaseMapPixels[i];
            std[0] += (p.r - mean[0]) * (p.r - mean[0]);
            std[1] += (p.g - mean[1]) * (p.g - mean[1]);
            std[2] += (p.b - mean[2]) * (p.b - mean[2]);
        }
        if (skinCount > 0)
        {
            std[0] = Mathf.Sqrt(std[0] / skinCount);
            std[1] = Mathf.Sqrt(std[1] / skinCount);
            std[2] = Mathf.Sqrt(std[2] / skinCount);
        }

        modifiedBaseMap = new Texture2D(baseMap.width, baseMap.height, baseMap.format, false);
        mat.SetTexture("_BaseColorMap", modifiedBaseMap);

        // ── Shirt init ─────────────────────────────────────────────────
        if (shirtMaskTexture != null)
        {
            originalShirtPixels = shirtMaskTexture.GetPixels();
            shirtAlbedoPixels = new Color[originalShirtPixels.Length];

            // Maschera binaria magenta con tolleranza alta per JPEG
            shirtMaskPixels = new Color[originalShirtPixels.Length];
            for (int i = 0; i < originalShirtPixels.Length; i++)
            {
                Color p = originalShirtPixels[i];
                bool isMagenta = p.r > 0.7f && p.g < 0.3f && p.b > 0.7f;
                shirtMaskPixels[i] = isMagenta ? Color.white : Color.black;
            }

            modifiedShirtMap = new Texture2D(
                shirtMaskTexture.width,
                shirtMaskTexture.height,
                shirtMaskTexture.format,
                false
            );
        }

        // ── Shirt skin mask init ───────────────────────────────────────
        if (shirtSkinMaskTexture != null)
            shirtSkinMaskPixels = shirtSkinMaskTexture.GetPixels();
    }

    void ApplySkinTintFromMask()
    {
        var renderer = hoiScenario.agentManager.GetComponentInChildren<SkinnedMeshRenderer>();
        if (renderer == null || skinMaskTexture == null)
            return;

        // Ripristina base map skin nel caso fosse stata sostituita dalla shirt
        var mat = renderer.material;
        mat.SetTexture("_BaseColorMap", modifiedBaseMap);

        uniformSampler.range = new FloatRange(0, skinTones.Length);
        Color skinTint = skinTones[(int)uniformSampler.Sample()];

        uniformSampler.range = new FloatRange(-0.02f, 0.02f);
        skinTint.r = Mathf.Clamp01(skinTint.r + uniformSampler.Sample());
        skinTint.g = Mathf.Clamp01(skinTint.g + uniformSampler.Sample());
        skinTint.b = Mathf.Clamp01(skinTint.b + uniformSampler.Sample());

        for (int i = 0; i < albedoPixels.Length; i++)
        {
            if (skinMaskPixels[i].r <= 0.5f)
            {
                albedoPixels[i] = originalBaseMapPixels[i];
                continue;
            }

            Color p = originalBaseMapPixels[i];
            float nr = std[0] > 0 ? (p.r - mean[0]) / std[0] : 0;
            float ng = std[1] > 0 ? (p.g - mean[1]) / std[1] : 0;
            float nb = std[2] > 0 ? (p.b - mean[2]) / std[2] : 0;

            albedoPixels[i] = new Color(
                Mathf.Clamp01(skinTint.r + nr * std[0]),
                Mathf.Clamp01(skinTint.g + ng * std[1]),
                Mathf.Clamp01(skinTint.b + nb * std[2]),
                p.a
            );
        }

        modifiedBaseMap.SetPixels(albedoPixels);
        modifiedBaseMap.Apply();
    }

    void ApplyShirtTintFromMask()
    {
        var renderer = hoiScenario.agentManager.GetComponentInChildren<SkinnedMeshRenderer>();
        if (renderer == null || shirtMaskTexture == null)
            return;

        // Colore maglietta casuale
        uniformSampler.range = new FloatRange(0, shirtColors.Length);
        Color shirtTint = shirtColors[(int)uniformSampler.Sample()];
        uniformSampler.range = new FloatRange(-0.05f, 0.05f);
        shirtTint.r = Mathf.Clamp01(shirtTint.r + uniformSampler.Sample());
        shirtTint.g = Mathf.Clamp01(shirtTint.g + uniformSampler.Sample());
        shirtTint.b = Mathf.Clamp01(shirtTint.b + uniformSampler.Sample());

        // Colore pelle casuale (stesso sistema di ApplySkinTintFromMask)
        uniformSampler.range = new FloatRange(0, skinTones.Length);
        Color skinTint = skinTones[(int)uniformSampler.Sample()];
        uniformSampler.range = new FloatRange(-0.02f, 0.02f);
        skinTint.r = Mathf.Clamp01(skinTint.r + uniformSampler.Sample());
        skinTint.g = Mathf.Clamp01(skinTint.g + uniformSampler.Sample());
        skinTint.b = Mathf.Clamp01(skinTint.b + uniformSampler.Sample());

        for (int i = 0; i < shirtAlbedoPixels.Length; i++)
        {
            Color p = originalShirtPixels[i];

            // 1. Pixel magenta → colore maglietta
            if (shirtMaskPixels[i].r > 0.5f)
            {
                shirtAlbedoPixels[i] = new Color(shirtTint.r, shirtTint.g, shirtTint.b, 1f);
            }
            // 2. Pixel pelle → tint pelle normalizzato
            else if (shirtSkinMaskPixels != null && shirtSkinMaskPixels[i].r > 0.5f)
            {
                float nr = std[0] > 0 ? (p.r - mean[0]) / std[0] : 0;
                float ng = std[1] > 0 ? (p.g - mean[1]) / std[1] : 0;
                float nb = std[2] > 0 ? (p.b - mean[2]) / std[2] : 0;

                shirtAlbedoPixels[i] = new Color(
                    Mathf.Clamp01(skinTint.r + nr * std[0]),
                    Mathf.Clamp01(skinTint.g + ng * std[1]),
                    Mathf.Clamp01(skinTint.b + nb * std[2]),
                    p.a
                );
            }
            // 3. Tutto il resto → mantieni originale
            else
            {
                shirtAlbedoPixels[i] = p;
            }
        }

        modifiedShirtMap.SetPixels(shirtAlbedoPixels);
        modifiedShirtMap.Apply();

        var mat = renderer.material;
        mat.SetTexture("_BaseColorMap", modifiedShirtMap);
    }

    protected override void OnIterationEnd()
    {
        ready = false;
    }

    protected override void OnScenarioComplete()
    {
        if (modifiedBaseMap != null)
        {
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(modifiedBaseMap);
            else
                UnityEngine.Object.DestroyImmediate(modifiedBaseMap);
            modifiedBaseMap = null;
        }

        if (modifiedShirtMap != null)
        {
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(modifiedShirtMap);
            else
                UnityEngine.Object.DestroyImmediate(modifiedShirtMap);
            modifiedShirtMap = null;
        }
    }
}
