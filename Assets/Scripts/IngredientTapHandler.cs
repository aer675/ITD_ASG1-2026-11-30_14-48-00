using System.Collections;
using UnityEngine;

public class IngredientTapHandler : MonoBehaviour
{
    public enum IngredientType { Kopi, Sugar, CondensedMilk }
    public IngredientType ingredientType;

    [Header("Juice")]
    [Tooltip("The visible ingredient model. Leave empty to use this object.")]
    public Transform visualRoot;
    public float flyDuration = 0.45f;
    [Tooltip("Arc height as a fraction of the distance to the cup.")]
    public float arcFactor = 0.5f;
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
        CupVisual cup = CupVisual.Instance;
        if (cup == null) return;

        Transform target = cup.ingredientTarget != null ? cup.ingredientTarget : cup.transform;

        GameObject clone = Instantiate(visualRoot.gameObject, visualRoot.position, visualRoot.rotation);
        clone.name = visualRoot.name + "_Flying";
        clone.transform.localScale = visualRoot.lossyScale * 0.6f;

        // Strip anything interactive so the copy is purely visual.
        foreach (Collider c in clone.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (MonoBehaviour mb in clone.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);

        FlyToTarget.Launch(clone, target, flyDuration, arcFactor, () =>
        {
            AudioManager.PlaySfx(SfxType.Pour);
            if (CupVisual.Instance != null) CupVisual.Instance.PlayReceive();
        });
    }
}
