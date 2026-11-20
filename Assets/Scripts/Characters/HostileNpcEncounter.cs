using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class HostileNpcEncounter : MonoBehaviour
{
    [SerializeField] private string combatScenePath;
    [SerializeField] private PlayerController player;
    [Tooltip("A scene component implementing ISceneTransitionScreen.")]
    [SerializeField] private MonoBehaviour transitionScreen;
    [SerializeField, Min(0f)] private float cancelWindow = 1.5f;
    [SerializeField] private bool traceTransition;

    private SessionStateService pendingSession;
    private Coroutine pendingLoad;
    private IDisposable controlsLock;

    private void OnEnable()
    {
        if (player != null)
        {
            player.EncounterStepComplete += OnEncounterStepComplete;
        }
    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.EncounterStepComplete -= OnEncounterStepComplete;
        }

        CancelPendingTransition();
        controlsLock?.Dispose();
        controlsLock = null;
    }

    private void OnEncounterStepComplete(Vector2 position)
    {
        if (!isActiveAndEnabled || (Vector2)transform.position != position
            || transitionScreen == null || !transitionScreen.isActiveAndEnabled
            || transitionScreen is not ISceneTransitionScreen screen)
        {

            return;
        }

        int buildIndex = SceneUtility.GetBuildIndexByScenePath(combatScenePath);

        if (buildIndex < 0)
        {
            Debug.LogError($"Combat scene '{combatScenePath}' is missing from the build scene list.", this);

            return;
        }

        SessionStateService session = SessionStateService.Instance;

        if (session == null || !session.TryBeginTransition(this))
        {
            Trace("request denied.");

            return;
        }

        pendingSession = session;
        Trace("request granted. Press Esc before loading to cancel.");

        try
        {
            controlsLock = player.BlockControls();

            if (!isActiveAndEnabled || !screen.TryShowImmediate() || pendingSession == null)
            {
                CancelPendingTransition();
                controlsLock?.Dispose();
                controlsLock = null;

                return;
            }

            pendingLoad = StartCoroutine(LoadCombat(buildIndex));
        }
        catch (Exception exception)
        {
            CancelPendingTransition();
            Debug.LogException(exception, this);
        }
    }

    private IEnumerator LoadCombat(int buildIndex)
    {
        float loadAt = Time.unscaledTime + cancelWindow;
        yield return null;
        yield return null;

        while (true)
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                pendingLoad = null;
                CancelPendingTransition();

                yield break;
            }

            if (Time.unscaledTime >= loadAt)
            {
                break;
            }

            yield return null;
        }

        pendingLoad = null;

        if (pendingSession == null || !pendingSession.isActiveAndEnabled
            || player == null || !player.isActiveAndEnabled
            || transitionScreen == null || !transitionScreen.isActiveAndEnabled)
        {
            CancelPendingTransition();

            yield break;
        }

        SessionStateService session = pendingSession;

        try
        {
            session.SetCombatDestination(this, combatScenePath);
            pendingSession = null;
            Trace($"loading {combatScenePath}.");
            SceneManager.LoadScene(buildIndex);
        }
        catch (Exception exception)
        {
            pendingSession = session;
            CancelPendingTransition();
            Debug.LogException(exception, this);
        }
    }

    private void CancelPendingTransition()
    {
        SessionStateService session = pendingSession;

        if (ReferenceEquals(session, null))
        {

            return;
        }

        pendingSession = null;

        if (pendingLoad != null)
        {
            StopCoroutine(pendingLoad);
            pendingLoad = null;
        }

        try
        {
            if (transitionScreen != null && transitionScreen is ISceneTransitionScreen screen)
            {
                screen.Hide();
            }
        }
        finally
        {
            controlsLock?.Dispose();
            controlsLock = null;

            if (session != null)
            {
                session.CancelTransition(this);
            }
        }

        Trace("cancelled before loading.");
    }

    private void Trace(string message)
    {
        if (traceTransition)
        {
            Debug.Log($"[Transition] Encounter {name}: {message}", this);
        }
    }
}
