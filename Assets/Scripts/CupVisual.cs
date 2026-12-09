using System.Collections;
using UnityEngine;

/// <summary>
/// Goes on the CUP child object inside the YakunStation prefab (NOT the station root, because
/// ImageTracker's pop-in animation scales the root). Shows liquid rising and changing colour,
/// and plays splash / steam / shake feedback.
/// </summary>
public class CupVisual : MonoBehaviour
{
    // Set in Awake, which runs when ImageTracker instantiates the prefab (even though it is then hidden).
    public static CupVisual Instance { get; private set; }

    [Header("Liquid")]
    [Tooltip("Object inside the cup that rises as ingredients are added (e.g. a flat disc).")]
    public Transform liquid;
    public Renderer liquidRenderer;
    [Tooltip("Local Y of the liquid when just visible at the bottom.")]
    public float liquidEmptyLocalY = 0f;
    [Tooltip("Local Y of the liquid when the cup looks full (just under the rim).")]
    public float liquidFullLocalY = 0.05f;
    [Tooltip("Total ingredient count at which the cup looks full. Biggest recipe is 5.")]
    public int fullAtTotal = 5;
    public float riseSpeed = 3f;
    public Color blackCoffeeColor = new Color(0.15f, 0.08f, 0.04f);
    public Color milkyCoffeeColor = new Color(0.62f, 0.45f, 0.30f);
    public int milkForFullColor = 2;

    [Header("Targets & Particles")]
    [Tooltip("Empty child at the cup mouth. Flying ingredients land here.")]
    public Transform ingredientTarget;
    public ParticleSystem splashParticles;
    public ParticleSystem steamParticles;

    private float currentLevel;
    private float targetLevel;
    private Color targetColor;
    private Material liquidMat;
    private Vector3 originalScale;
    private Quaternion originalRotation;
    private Coroutine animRoutine;

    void Awake()
    {
        Instance = this;
        originalScale = transform.localScale;
        originalRotation = transform.localRotation;
        if (ingredientTarget == null) ingredientTarget = transform;
        if (liquidRenderer != null) liquidMat = liquidRenderer.material;
        targetColor = blackCoffeeColor;
        ApplyLiquid();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnDisable()
    {
        // Station hidden (image lost): make sure a half-finished animation does not leave the cup distorted.
        transform.localScale = originalScale;
        transform.localRotation = originalRotation;
        animRoutine = null;
    }

    void Update()
    {
        currentLevel = Mathf.MoveTowards(currentLevel, targetLevel, riseSpeed * Time.deltaTime);
        ApplyLiquid();
    }

    private void ApplyLiquid()
    {
        if (liquid != null)
        {
            bool show = currentLevel > 0.001f;
            if (liquid.gameObject.activeSelf != show) liquid.gameObject.SetActive(show);

            Vector3 p = liquid.localPosition;
            p.y = Mathf.Lerp(liquidEmptyLocalY, liquidFullLocalY, currentLevel);
            liquid.localPosition = p;
        }

        if (liquidMat != null)
        {
            Color current = liquidMat.HasProperty("_BaseColor") ? liquidMat.GetColor("_BaseColor") :
                            liquidMat.HasProperty("_Color") ? liquidMat.GetColor("_Color") : targetColor;
            Color c = Color.Lerp(current, targetColor, Time.deltaTime * 6f);
            if (liquidMat.HasProperty("_BaseColor")) liquidMat.SetColor("_BaseColor", c);
            if (liquidMat.HasProperty("_Color")) liquidMat.SetColor("_Color", c);
        }
    }

    // Called by BrewingManager whenever the cup contents change.
    public void UpdateVisual(int kopi, int sugar, int milk)
    {
        int total = kopi + sugar + milk;
        targetLevel = total <= 0 ? 0f : Mathf.Clamp01(Mathf.Max(0.2f, total / (float)Mathf.Max(1, fullAtTotal)));

        float milkT = milkForFullColor > 0 ? Mathf.Clamp01(milk / (float)milkForFullColor) : 0f;
        targetColor = Color.Lerp(blackCoffeeColor, milkyCoffeeColor, milkT);
    }

    // Ingredient landed in the cup.
    public void PlayReceive()
    {
        if (splashParticles != null) splashParticles.Play();
        StartAnim(Punch(0.08f, 0.18f));
    }

    // Correct brew.
    public void PlaySuccess()
    {
        if (steamParticles != null) steamParticles.Play();
        StartAnim(Punch(0.12f, 0.35f));
    }

    // Wrong brew.
    public void PlayFail()
    {
        StartAnim(Shake(0.4f));
    }

    private void StartAnim(IEnumerator routine)
    {
        if (!isActiveAndEnabled) return;

        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            transform.localScale = originalScale;
            transform.localRotation = originalRotation;
        }
        animRoutine = StartCoroutine(routine);
    }

    private IEnumerator Punch(float amount, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            transform.localScale = originalScale * (1f + amount * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        transform.localScale = originalScale;
        animRoutine = null;
    }

    private IEnumerator Shake(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float angle = Mathf.Sin(k * Mathf.PI * 6f) * 8f * (1f - k);
            transform.localRotation = originalRotation * Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
        transform.localRotation = originalRotation;
        animRoutine = null;
    }
}
