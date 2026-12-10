using System.Collections;
using UnityEngine;

public class IngredientTapHandler : MonoBehaviour
{
    // Clear = put this on the CUP (with a collider) so tapping the cup empties it.
    public enum IngredientType { Kopi, Sugar, CondensedMilk, Clear }
    public IngredientType ingredientType;

    [Header("Juice")]
    [Tooltip("The visible ingredient model. Leave empty to use this object.")]
    public Transform visualRoot;
    public float flyDuration = 0.45f;
    [Tooltip("Arc height as a fraction of the distance to the cup.")]
    public float arcFactor = 0.5f;
    [Tooltip("Hard cap on how high the flying copy arcs, in metres.")]
    public float maxArcHeight = 0.12f;
    [Tooltip("Size of the flying copy relative to the real ingredient.")]
    public float flyingScale = 0.6f;
    [Tooltip("Untick to switch the flying copy off completely (for isolating bugs).")]
    public bool enableFlyingCopy = true;
    [Tooltip("How much the ingredient bounces when tapped (0.15 = 15%).")]
    public float tapPunch = 0.15f;

    private UIManager ui;
    private BrewingManager manager;
    private Vector3 baseScale;
    private Coroutine punchRoutine;

    void Awake()
    {
        if (visualRoot == null) visualRoot = transform;
        baseScale = visualRoot.localScale;
    }

    void OnDisable()
    {
        if (visualRoot != null) visualRoot.localScale = baseScale;
        punchRoutine = null;
    }

    // Hook this to XR Simple Interactable -> Select -> Select Entered
    public void OnTapped()
    {
        if (ui == null) ui = FindFirstObjectByType<UIManager>();
        if (ui != null && !ui.IsBrewingActive()) return;

        if (manager == null) manager = FindFirstObjectByType<BrewingManager>();
        if (manager == null) return;

        bool added = false;
        switch (ingredientType)
        {
            case IngredientType.Clear:
                manager.ClearCup();
                if (CupVisual.Instance != null) CupVisual.Instance.PlayReceive();
                return;
            case IngredientType.Kopi:
                added = manager.AddKopi();
                break;
            case IngredientType.Sugar:
                added = manager.AddSugar();
                break;
            case IngredientType.CondensedMilk:
                added = manager.AddCondensedMilk();
                break;
        }

        // Cup is at its limit for this ingredient: BrewingManager already played the error sound.
        if (!added) return;

        AudioManager.PlaySfx(SfxType.IngredientTap);
        Punch();
        LaunchFlyingCopy();
    }

    private void Punch()
    {
        if (!isActiveAndEnabled) return;

        if (punchRoutine != null)
        {
            StopCoroutine(punchRoutine);
            visualRoot.localScale = baseScale;
        }
        punchRoutine = StartCoroutine(PunchRoutine());
    }

    private IEnumerator PunchRoutine()
    {
        const float duration = 0.2f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            visualRoot.localScale = baseScale * (1f + tapPunch * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        visualRoot.localScale = baseScale;
        punchRoutine = null;
    }

    // Clones the ingredient model and arcs it into the cup. This is the "AR objects interact" moment.
    private void LaunchFlyingCopy()
    {
        if (!enableFlyingCopy) return;

        CupVisual cup = CupVisual.Instance;
        if (cup == null) return;

        Transform target = cup.ingredientTarget != null ? cup.ingredientTarget : cup.transform;

        GameObject clone = Instantiate(visualRoot.gameObject, visualRoot.position, visualRoot.rotation);
        clone.name = visualRoot.name + "_Flying";
        clone.transform.localScale = visualRoot.lossyScale * flyingScale;

        // Strip anything interactive so the copy is purely visual.
        foreach (Collider c in clone.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (MonoBehaviour mb in clone.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);

        FlyToTarget.Launch(clone, target, flyDuration, arcFactor, maxArcHeight, () =>
        {
            AudioManager.PlaySfx(SfxType.Pour);
            if (CupVisual.Instance != null) CupVisual.Instance.PlayReceive();
        });
    }
}