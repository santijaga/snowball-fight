using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class CombatSceneEntry : MonoBehaviour
{
    private static readonly EquipmentSlot[] EquipmentSlots =
        (EquipmentSlot[])Enum.GetValues(typeof(EquipmentSlot));

    private IReadOnlyList<PartyMember> members;

    private void Awake()
    {
        if (SessionStateService.Instance != null && SessionStateService.Instance.TryConsumeCombatTransition(gameObject.scene))
        {
            members = PartyService.Instance?.Members;
        }
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(12, 12, Mathf.Min(440, Screen.width - 24), Screen.height - 24));
        GUILayout.BeginVertical(GUI.skin.box);

        if (members == null)
        {
            GUILayout.Label("No active encounter.");
        }
        else
        {
            GUILayout.Label("Combat party");

            foreach (PartyMember member in members)
            {
                GUILayout.Label($"{member.Name}  |  HP {member.CurrentHealth}/{member.MaximumHealth}"
                    + $"  |  MP {member.CurrentMana}/{member.MaximumMana}");

                foreach (EquipmentSlot slot in EquipmentSlots)
                {
                    ItemDefinition item = member.GetEquipment(slot);

                    if (item != null)
                    {
                        GUILayout.Label($"  {slot}: {GameLocalization.Text(item.NameKey)}");
                    }
                }
            }
        }

        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
}
