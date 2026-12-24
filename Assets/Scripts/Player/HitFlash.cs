using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HitFlash : MonoBehaviour, IPoolResettable
{
    public static HitFlash Instance { get; private set; }

    [Header("Settings")]
    public float flashDuration = 0.12f;
    public Color flashColor = Color.white;

    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly List<Material[]> origMats = new List<Material[]>();
    private readonly List<Material[]> flashMats = new List<Material[]>();
    private bool flashing;
    private Coroutine flashCoroutine;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    void Start()
    {
        EnsureCachedMaterials();
    }

    public void Flash()
    {
        if (flashing) return;
        flashCoroutine = StartCoroutine(FlashCoroutine());
    }

    public void OnPoolGet()
    {
        RestoreMaterials();
        flashing = false;
    }

    public void OnPoolRelease()
    {
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = null;
        RestoreMaterials();
        flashing = false;
    }

    void OnDestroy()
    {
        OnPoolRelease();
        foreach (Material[] mats in flashMats)
        {
            if (mats == null) continue;
            foreach (Material mat in mats)
                if (mat != null) Destroy(mat);
        }
        flashMats.Clear();
        if (Instance == this) Instance = null;
    }

    IEnumerator FlashCoroutine()
    {
        flashing = true;
        EnsureCachedMaterials();

        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] == null) continue;
            for (int j = 0; j < flashMats[i].Length; j++)
            {
                flashMats[i][j].color = flashColor;
                if (flashMats[i][j].HasProperty("_EmissionColor"))
                    flashMats[i][j].SetColor("_EmissionColor", flashColor);
                flashMats[i][j].EnableKeyword("_EMISSION");
            }
            renderers[i].materials = flashMats[i];
        }

        yield return new WaitForSeconds(flashDuration);
        RestoreMaterials();
        flashing = false;
        flashCoroutine = null;
    }

    private void EnsureCachedMaterials()
    {
        if (renderers.Count > 0) return;

        GetComponentsInChildren<Renderer>(true, renderers);
        foreach (Renderer renderer in renderers)
        {
            Material[] originals = renderer.sharedMaterials;
            origMats.Add(originals);
            var clones = new Material[originals.Length];
            for (int j = 0; j < originals.Length; j++)
                clones[j] = originals[j] != null ? new Material(originals[j]) : null;
            flashMats.Add(clones);
        }
    }

    private void RestoreMaterials()
    {
        for (int i = 0; i < renderers.Count && i < origMats.Count; i++)
        {
            if (renderers[i] != null)
                renderers[i].materials = origMats[i];
        }
    }
}
