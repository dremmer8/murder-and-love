using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// After Jason's phase-29 pager, looking at a running washer offers Collect Clothes
/// and starts the completion ending. Built at runtime so locked minigame colliders
/// do not block the prompt.
/// </summary>
public class WashingMachineCollectClothesEnding : MonoBehaviour
{
    public const int RequiredProgression = 29;
    const string PromptFallback = "[E] Collect Clothes (Ending)";

    [SerializeField] DoWorkTrigger doWorkTrigger;
    [SerializeField] Vector3 colliderSize = new Vector3(0.9f, 1.25f, 0.9f);
    [SerializeField] Vector3 colliderCenter = new Vector3(0f, 0.62f, 0.15f);

    static bool s_endingUnlocked;

    Interactable _interactable;
    Collider _collider;
    bool _built;

    public static void ResetPlaySessionStaticState() => s_endingUnlocked = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticStateOnDomainReload() => ResetPlaySessionStaticState();

    void Awake()
    {
        ResolveDoWorkTrigger();
    }

    void OnDestroy()
    {
        UnsubscribeInteractable();
    }

    void Update()
    {
        bool available = IsAvailable();
        if (available)
            EnsureInteractable();
        ApplyAvailability(available);
    }

    void ResolveDoWorkTrigger()
    {
        if (doWorkTrigger != null)
            return;

        doWorkTrigger = GetComponent<DoWorkTrigger>()
            ?? GetComponentInParent<DoWorkTrigger>()
            ?? GetComponentInChildren<DoWorkTrigger>(true);

        if (doWorkTrigger != null)
            return;

        WashingMachineClothOperator cloth = GetComponent<WashingMachineClothOperator>()
            ?? GetComponentInChildren<WashingMachineClothOperator>(true)
            ?? GetComponentInParent<WashingMachineClothOperator>();
        if (cloth != null)
            doWorkTrigger = cloth.doWorkTrigger;
    }

    void EnsureInteractable()
    {
        if (_built)
            return;

        _built = true;

        BoxCollider hostBox = GetComponent<BoxCollider>();
        if (hostBox != null)
        {
            colliderSize = AbsVector(hostBox.size);
            colliderCenter = hostBox.center;
        }

        Transform host = transform.Find("CollectClothesEnding");
        GameObject go;
        if (host == null)
        {
            go = new GameObject("CollectClothesEnding");
            host = go.transform;
            host.SetParent(transform, false);
            host.localPosition = Vector3.zero;
            host.localRotation = Quaternion.identity;
        }
        else
        {
            go = host.gameObject;
        }

        host.localScale = PositiveChildScale();

        int interactableLayer = GameLayers.InteractableIndex;
        if (interactableLayer >= 0)
            go.layer = interactableLayer;

        var box = go.GetComponent<BoxCollider>();
        if (box == null)
            box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = AbsVector(colliderSize);
        box.center = colliderCenter;
        _collider = box;

        _interactable = go.GetComponent<Interactable>();
        if (_interactable == null)
            _interactable = go.AddComponent<Interactable>();

        if (_interactable.onInteract == null)
            _interactable.onInteract = new UnityEvent();

        _interactable.type = Interactable.InteractionType.Event;
        _interactable.SetInteractionHint(LocalizationKeys.HintCollectClothesEnding, PromptFallback);
        _interactable.onInteract.RemoveListener(CollectClothes);
        _interactable.onInteract.AddListener(CollectClothes);
    }

    Vector3 PositiveChildScale()
    {
        Vector3 parentScale = transform.lossyScale;
        return new Vector3(
            PositiveLocalAxis(parentScale.x),
            PositiveLocalAxis(parentScale.y),
            PositiveLocalAxis(parentScale.z));
    }

    static float PositiveLocalAxis(float parentLossy)
    {
        if (Mathf.Abs(parentLossy) < 1e-4f)
            return 1f;
        return Mathf.Sign(parentLossy) < 0f ? -1f : 1f;
    }

    static Vector3 AbsVector(Vector3 value)
    {
        return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
    }

    bool IsAvailable()
    {
        if (doWorkTrigger == null || !doWorkTrigger.IsWorking)
            return false;

        if (GameStateManager.CurrentState != GameState.Gameplay)
            return false;

        if (MinigameActivator.IsAnyActive)
            return false;

        if (GameManager.Instance != null
            && (GameManager.Instance.HasReachedEnding || GameManager.Instance.IsCutscenePlaying))
            return false;

        int progression = GlobalVariableOperator.Instance != null
            ? GlobalVariableOperator.Instance.GameProgression
            : 0;

        if (progression >= RequiredProgression)
            s_endingUnlocked = true;

        return s_endingUnlocked;
    }

    void ApplyAvailability(bool available)
    {
        if (_collider == null)
            return;

        if (_collider.enabled != available)
            _collider.enabled = available;
    }

    void UnsubscribeInteractable()
    {
        Interactable interactable = _interactable;
        _interactable = null;
        _collider = null;

        if (interactable == null)
            return;

        UnityEvent ev = interactable.onInteract;
        if (ev == null)
            return;

        ev.RemoveListener(CollectClothes);
    }

    public void CollectClothes()
    {
        if (!IsAvailable())
            return;

        if (GameManager.Instance == null)
        {
            Debug.LogWarning($"{name}: No GameManager — cannot start the completion ending.", this);
            return;
        }

        ApplyAvailability(false);
        GameManager.Instance.PlayEndingCutscene(GameManager.CompletionEndingCinematicIndex);
    }
}
