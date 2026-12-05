using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class HostileNpcEncounter : MonoBehaviour
{
    [SerializeField] private string combatScenePath;
    [SerializeField] private PlayerController player;
    [SerializeField] private MonoBehaviour transitionScreen;
    [SerializeField] private float cancelWindow = 1.5f;
    [SerializeField] private bool traceTransition;

    private SessionStateService pendingSession;
    private IDisposable controlsLock;

    private void OnEnable()
    {
        player.EncounterStepComplete += OnEncounterStepComplete;
    }

    private void OnDisable()
    {
        player.EncounterStepComplete -= OnEncounterStepComplete;
        StopAllCoroutines();
        CancelPendingTransition();
        controlsLock?.Dispose();
        controlsLock = null;
    }

    private void OnEncounterStepComplete(Vector2 position)
    {
        if((Vector2)transform.position != position)
        {
            return;
        }

        SessionStateService session = SessionStateService.Instance;
        if (!session.TryBeginTransition(this))
        {
            Trace("request denied");
            return;
        }

        pendingSession = session;

        Trace("request granted. Press Esc before loading to cancel.");
        controlsLock = player.BlockControls();
        if (!((ISceneTransitionScreen)transitionScreen).TryShowImmediate())
        {
            CancelPendingTransition();
            return;
        }

        StartCoroutine(LoadCombat());
    }

    private IEnumerator LoadCombat()
    {
        float loadAt = Time.unscaledTime + cancelWindow;
        yield return null;

        while (Time.unscaledTime < loadAt)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CancelPendingTransition();
                yield break;
            }

            yield return null;
        }

        pendingSession.SetCombatDestination(combatScenePath);
        pendingSession = null;
        Trace($"loading {combatScenePath}.");
        SceneManager.LoadScene(combatScenePath);
    }

    private void CancelPendingTransition()
    {
        if(pendingSession == null)
        {
            return;
        }

        ((ISceneTransitionScreen)transitionScreen).Hide();
        controlsLock.Dispose();
        controlsLock = null;
        pendingSession.CancelTransition(this);
        pendingSession = null;
        Trace("cancelled before loading");
    }

    private void Trace(string message)
    {
        if(traceTransition)
        {
            Debug.Log($"[Transition] Encounter {name}: {message}", this);
        }
    }
}
