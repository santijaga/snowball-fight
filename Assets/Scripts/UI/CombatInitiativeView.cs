using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public sealed class CombatInitiativeView : MonoBehaviour
{
    [SerializeField] private CombatInitiative.Combatant[] standard = Array.Empty<CombatInitiative.Combatant>();
    [SerializeField] private CombatInitiative.Combatant[] cascade = Array.Empty<CombatInitiative.Combatant>();
    [SerializeField] private int tieSeed = 1;
    [SerializeField] private TMP_Text output;
    [SerializeField] private Button advanceButton;
    [SerializeField] private Button actButton;
    [SerializeField] private Button waitButton;

    private CombatInitiative queue;
    private string scenario;

    private void OnEnable()
    {
        GetComponent<CanvasGroup>().interactable = true;
        LoadStandard();
    }

    private void OnDisable() => GetComponent<CanvasGroup>().interactable = false;

    public void LoadStandard() => Load(standard, "Standard");
    public void LoadCascade() => Load(cascade, "Cascade");
    public void Act() => Complete(false);
    public void Wait() => Complete(true);

    public void Advance()
    {
        queue.Advance();
        Refresh();
    }

    private void Load(CombatInitiative.Combatant[] roster, string name)
    {
        queue = new CombatInitiative(roster, tieSeed);
        scenario = name;
        Refresh();
    }

    private void Complete(bool wait)
    {
        queue.CompleteTurn(wait);
        Refresh();
    }

    private void Refresh()
    {
        var rows = queue.Scheduled.Select(slot =>
            $"+{slot.Key - queue.Tick} | {(slot.Value.enemy ? "E" : "P")} {slot.Value.displayName} ({slot.Value.Agility}) | tick {slot.Key}");
        var trace = queue.Collisions.Select(hit =>
            $"Tick {hit.Tick}: {hit.Winner} stays, {hit.Displaced} moves to {hit.Tick + 1}");

        output.text = $"{scenario} | Tick {queue.Tick} | Active: {queue.Active?.displayName ?? "none"}\n" +
            string.Join("\n", rows.Concat(trace));
        bool active = queue.Active.HasValue;
        advanceButton.interactable = !active && queue.Scheduled.Count > 0;
        actButton.interactable = active;
        waitButton.interactable = active;
    }
}
