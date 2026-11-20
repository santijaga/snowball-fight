using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SessionStateService : MonoBehaviour
{
    public static SessionStateService Instance { get; private set; }

    public string PreviousSceneName { get; private set; }
    public string PreviousSceneId { get; private set; }
    public string SourceTransitionId { get; private set; }
    public string TargetTransitionId { get; private set; }
    public string TargetScene { get; private set; }

    private readonly HashSet<string> recruitedNpcs = new(StringComparer.Ordinal);

    public bool IsNpcRecruited(string id) => !string.IsNullOrWhiteSpace(id) && recruitedNpcs.Contains(id);

    public void MarkNpcRecruited(string id)
    {
        if (isActiveAndEnabled && !string.IsNullOrWhiteSpace(id))
        {
            recruitedNpcs.Add(id);
        }
    }

    public PartyMember ControlledMember { get; private set; }

    public void SetControlledMember(PartyMember member)
    {
        if (isActiveAndEnabled)
        {
            ControlledMember = member;
        }
    }

    private MonoBehaviour transitionOwner;
    private bool transitionInProgress;
    private bool combatPending;
    private string savedPreviousSceneName;
    private string savedPreviousSceneId;
    private string savedSourceTransitionId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateSession()
    {
        if (Instance != null)
        {

            return;
        }

        GameObject sessionObject = new(nameof(SessionStateService));
        sessionObject.AddComponent<SessionStateService>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);

            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void ResetSession()
    {
        recruitedNpcs.Clear();
        ControlledMember = null;
        PreviousSceneName = null;
        PreviousSceneId = null;
        SourceTransitionId = null;
        ClearPendingTransition();
    }

    public bool TryBeginTransition(MonoBehaviour owner)
    {
        if (!isActiveAndEnabled || owner == null || transitionInProgress)
        {

            return false;
        }

        transitionOwner = owner;
        transitionInProgress = true;
        savedPreviousSceneName = PreviousSceneName;
        savedPreviousSceneId = PreviousSceneId;
        savedSourceTransitionId = SourceTransitionId;

        return true;
    }

    public void SetDestination(TransitionPoint owner, string sourceScene, string sourceId,
        string targetScene, string targetId)
    {
        if (!transitionInProgress || transitionOwner != owner)
        {
            throw new InvalidOperationException("Only the active transition point can set the destination.");
        }

        PreviousSceneId = sourceScene;
        PreviousSceneName = owner.gameObject.scene.name;
        SourceTransitionId = sourceId;
        TargetScene = targetScene;
        TargetTransitionId = targetId;
    }

    public void CancelTransition(MonoBehaviour owner)
    {
        if (!transitionInProgress || transitionOwner != owner)
        {

            return;
        }

        PreviousSceneName = savedPreviousSceneName;
        PreviousSceneId = savedPreviousSceneId;
        SourceTransitionId = savedSourceTransitionId;
        ClearPendingTransition();
    }

    public void SetCombatDestination(MonoBehaviour owner, string scenePath)
    {
        if (!transitionInProgress || transitionOwner != owner)
        {
            throw new InvalidOperationException("Only the active transition owner can set the combat destination.");
        }

        TargetScene = scenePath;
        combatPending = true;
    }

    public bool TryConsumeCombatTransition(Scene scene)
    {
        if (!combatPending || !string.Equals(TargetScene, scene.path, StringComparison.OrdinalIgnoreCase))
        {

            return false;
        }

        ClearPendingTransition();

        return true;
    }

    public void InitializePlayer(GameObject player)
    {
        if (!isActiveAndEnabled || combatPending)
        {

            return;
        }

        if (player == null || !player.TryGetComponent(out PlayerController controller)
            || !controller.isActiveAndEnabled)
        {
            Debug.LogError("Session spawn requires an active PlayerController.", this);
            ClearPendingTransition();

            return;
        }

        Scene scene = player.scene;
        Vector3 position;
        Vector2 facing;

        if (!string.IsNullOrWhiteSpace(TargetTransitionId))
        {
            if (TargetScene != scene.name && TargetScene != scene.path)
            {
                Debug.LogError($"Pending transition targets '{TargetScene}', but the player is in '{scene.path}'.", player);
                ClearPendingTransition();

                return;
            }

            TransitionPoint selected = null;

            foreach (TransitionPoint point in ActiveComponents<TransitionPoint>(scene))
            {
                if (point.Id != TargetTransitionId)
                {
                    continue;
                }

                if (selected == null)
                {
                    selected = point;
                }
                else
                {
                    Debug.LogWarning($"Duplicate transition ID '{TargetTransitionId}' in '{scene.name}'. Using the first active point '{selected.name}' in hierarchy order.", point);
                }
            }

            if (selected == null)
            {
                Debug.LogError($"TransitionPoint '{TargetTransitionId}' was not found in '{scene.name}'. Player was not repositioned.", player);
                ClearPendingTransition();

                return;
            }

            position = selected.SpawnPosition;
            facing = selected.SpawnFacing;
        }
        else
        {
            StartingPoint selected = null;

            foreach (StartingPoint point in ActiveComponents<StartingPoint>(scene))
            {
                if (selected == null)
                {
                    selected = point;
                }
                else
                {
                    Debug.LogWarning($"Multiple StartingPoints in '{scene.name}'. Using '{selected.name}'.", point);
                }
            }

            if (selected == null)
            {
                Debug.LogError($"StartingPoint was not found in '{scene.name}'. Player was not repositioned.", player);
                ClearPendingTransition();

                return;
            }

            position = selected.SpawnPosition;
            facing = selected.SpawnFacing;
        }

        // TeleportTo never raises StepComplete, including when the offset is zero.
        controller.TeleportTo(position, facing);
        ClearPendingTransition();
    }

    private static IEnumerable<T> ActiveComponents<T>(Scene scene) where T : MonoBehaviour
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (T component in root.GetComponentsInChildren<T>())
            {
                if (component.isActiveAndEnabled)
                {
                    yield return component;
                }
            }
        }
    }

    private void ClearPendingTransition()
    {
        TargetScene = null;
        TargetTransitionId = null;
        transitionOwner = null;
        transitionInProgress = false;
        combatPending = false;
        savedPreviousSceneName = null;
        savedPreviousSceneId = null;
        savedSourceTransitionId = null;
    }
}
