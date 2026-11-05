using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// After the player leaves the backroom (Mandy smoking / game_progression 26),
/// looking at a washer they already started offers Collect Clothes and starts
/// the completion ending.
/// </summary>
public class WashingMachineCollectClothesEnding : MonoBehaviour
{
    public const int RequiredProgression = 26;
    const string PromptFallback = "[E] Collect Clothes (Ending)";

    [SerializeField] DoWorkTrigger doWorkTrigger;
    [SerializeField] Vector3 colliderSize = new Vector3(0.9f, 1.25f, 0.9f);
    [SerializeField] Vector3 colliderCenter = new Vector3(0f, 0.62f, 0.15f);

    static bool s_endingUnlocked;

    Interactable _interactable;
    Collider _collider;
    BoxCollider _hostCollider;
    MinigameActivator _minigame;
    bool _built;
    bool _disabledHostCollider;

    public static void ResetPlaySessionStaticState() => s_endingUnlocked = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticStateOnDomainReload() => ResetPlaySessionStaticState();

    void Awake()
    {
        _minigame = GetComponent<MinigameActivator>()
            ?? GetComponentInParent<MinigameActivator>();
        _hostCollider = GetComponent<BoxCollider>();
        ResolveDoWorkTrigger();
    }

    void OnDestroy()
    {
        RestoreHostCollider();
        UnsubscribeInteractable();
    }

    void Update()
    {
        ResolveDoWorkTrigger();
        TryUnlockFromProgression();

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

    void TryUnlockFromProgression()
    {
        if (s_endingUnlocked)
            return;

        int progression = GlobalVariableOperator.Instance != null
            ? GlobalVariableOperator.Instance.GameProgression
            : 0;

        if (progression >= RequiredProgression)
            s_endingUnlocked = true;
    }

    void EnsureInteractable()
    {
        if (_built)
            return;

        _built = true;

        if (_hostCollider != null)
        {
            colliderSize = AbsVector(_hostCollider.size);
            colliderCenter = _hostCollider.center;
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

    bool MachineWasActivated()
    {
        if (doWorkTrigger != null && doWorkTrigger.IsWorking)
            return true;

        // Minigame lock means this washer already ran even if the DoWork reference is missing.
        return _minigame != null && _minigame.IsInteractionLocked;
    }

    bool IsAvailable()
    {
        if (!s_endingUnlocked)
            return false;

        if (!MachineWasActivated())
            return false;

        if (GameStateManager.CurrentState != GameState.Gameplay)
            return false;

        if (MinigameActivator.IsAnyActive)
            return false;

        if (GameManager.Instance != null
            && (GameManager.Instance.HasReachedEnding || GameManager.Instance.IsCutscenePlaying))
            return false;

        return true;
    }

    void ApplyAvailability(bool available)
    {
        if (available)
            DisableHostColliderForEnding();
        else
            RestoreHostCollider();

        if (_collider != null && _collider.enabled != available)
            _collider.enabled = available;
    }

    void DisableHostColliderForEnding()
    {
        if (_hostCollider == null || _disabledHostCollider)
            return;

        _hostCollider.enabled = false;
        _disabledHostCollider = true;
    }

    void RestoreHostCollider()
    {
        if (!_disabledHostCollider || _hostCollider == null)
            return;

        // Keep locked minigames from becoming startable again.
        if (_minigame == null || !_minigame.IsInteractionLocked)
            _hostCollider.enabled = true;

        _disabledHostCollider = false;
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
