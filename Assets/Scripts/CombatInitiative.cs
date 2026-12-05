using System; // Provides Serializable and Math.Max.
using System.Collections.Generic; // Provides the sorted dictionary, list, and read-only interfaces.
using System.Linq; // Provides First() to read the earliest scheduled entry.
using UnityEngine; // Provides Range for the Inspector.

internal sealed class CombatInitiative // Keeps the queue internal to the assembly and prevents subclasses.
{ // Begin the initiative queue.
    [Serializable] // Lets Unity serialize combatants in the encounter roster.
    internal struct Combatant // Holds the data each participant needs for initiative.
    { // Begin the combatant definition.
        public string displayName; // Name shown in the queue and collision log.
        [Range(1, 99)] public int agility; // Exposes agility as a 1-99 slider in the Inspector.
        public bool enemy; // Identifies the side for tie-breaking.

        public int Agility => PartyRules.ClampStat(agility); // Enforces the agility range when the queue reads it.
    } // End the combatant definition.

    private readonly SortedDictionary<long, Combatant> scheduled = new(); // Stores one combatant per tick, earliest first.
    private readonly List<(long Tick, string Winner, string Displaced)> collisions = new(); // Records the winner and loser at each contested tick.
    private readonly System.Random random; // Breaks ties when agility and side match.

    public long Tick { get; private set; } // Holds the current tick on the shared battle clock.
    public Combatant? Active { get; private set; } // Holds the combatant currently taking a turn, if any.
    public IReadOnlyDictionary<long, Combatant> Scheduled => scheduled; // Lets the panel read the upcoming turns.
    public IReadOnlyList<(long Tick, string Winner, string Displaced)> Collisions => collisions; // Lets the panel read the collision log.

    public CombatInitiative(Combatant[] roster, int seed) // Creates a queue for the chosen roster.
    { // Begin initial scheduling.
        random = new System.Random(seed); // Makes tie-breaks repeatable for the same sequence of events.

        foreach (Combatant combatant in roster) // Give every participant a first turn.
        { // Schedule one participant.
            Schedule(combatant, 100 - combatant.Agility); // Higher agility gives an earlier first turn from tick zero.
        } // Continue with the next participant.
    } // Finish building the initial queue.

    private void Schedule(Combatant incoming, long tick) // Tries to place a participant at the requested tick.
    { // Begin slot resolution.
        while (scheduled.TryGetValue(tick, out Combatant occupant)) // Check whether the requested slot is occupied.
        { // Resolve the contested slot.
            if (WinsCollision(incoming, occupant)) // Check whether the incoming participant has priority.
            { // Replace the occupant when the incoming participant wins.
                scheduled[tick] = incoming; // Give the contested slot to the winner.
                incoming = occupant; // Carry the displaced occupant forward to the next slot.
            } // The remaining candidate is the loser.

            collisions.Add((tick, scheduled[tick].displayName, incoming.displayName)); // Log who stayed and who was displaced.
            tick++; // Try the following tick and check its priority again if occupied.
        } // Stop once the current candidate reaches an empty slot.

        scheduled.Add(tick, incoming); // Place the remaining candidate in that empty slot.
    } // Finish scheduling.

    private bool WinsCollision(Combatant incoming, Combatant occupant) // Decides whether the incoming participant wins the slot.
    { // Apply the tie-break rules in order.
        if (incoming.Agility != occupant.Agility) // Use agility first when the values differ.
        { // Resolve the agility comparison.

            return incoming.Agility > occupant.Agility; // The higher-agility participant wins.
        } // Equal agility falls through to the side check.

        if (incoming.enemy != occupant.enemy) // Check whether the tied participants are on opposite sides.
        { // Apply enemy priority for a cross-side tie.

            return incoming.enemy; // The incoming participant wins if they are the enemy.
        } // A same-side tie falls through to the random draw.

        return random.Next(2) == 0; // Give either participant an equal chance in a complete tie.
    } // End the priority check.

    public void Advance() // Starts the next scheduled turn.
    { // Begin advancing the clock.
        if (Active.HasValue || scheduled.Count == 0) // Require the current turn to be over and a next turn to exist.
        { // Handle a state where advancing is unavailable.

            return; // Leave the clock and queue as they are.
        } // Continue once the next turn can start.

        var next = scheduled.First(); // Read the entry at the earliest scheduled tick.
        scheduled.Remove(next.Key); // Take that entry out of the waiting queue.
        Tick = next.Key; // Move the shared clock to the start of that turn.
        Active = next.Value; // Mark that participant as active.
    } // End the advance step.

    public void CompleteTurn(bool wait) // Finishes the active turn and schedules the participant again.
    { // Begin turn completion.
        if (Active is not Combatant combatant) // Require an active participant and capture their data.
        { // Handle a completion request with no active turn.

            return; // Leave the queue as it is.
        } // Continue with the captured participant.

        int delay = 100 - combatant.Agility; // Calculate the delay for a normal turn.
        collisions.Clear(); // Start a fresh collision log for this action.
        Schedule(combatant, Tick + (wait ? Math.Max(1, delay / 2) : delay)); // Use the full delay or halve it for Wait, with a one-tick minimum.
        Active = null; // End the active turn so Advance can start the next one.
    } // Let the panel show the result before the clock advances.
} // End the initiative queue.
