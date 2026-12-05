using System;
using System.Collections.Generic;
using UnityEngine;

public class CombatSceneEntry : MonoBehaviour
{
    private IReadOnlyList<PartyMember> members = Array.Empty<PartyMember>();

    private void Awake()
    {
        //if (SessionStateService.Instance.TryConsumeCombatTransition(gameObject.scene))
        //{
            members = PartyService.Instance.Members;
        //}
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(12, 12, 440, Screen.height - 24));
        foreach (PartyMember member in members)
        {
            GUILayout.Label($"{member.Name} | HP {member.CurrentHealth}/{member.MaximumHealth}"
                + $" | MP {member.CurrentMana}/{member.MaximumMana}");

            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                ItemDefinition item = member.GetEquipment(slot);
                if (item != null)
                {
                    GUILayout.Label($" {slot}: {GameLocalization.Text(item.NameKey)}");
                }
            }
        }
        GUILayout.EndArea();
    }
}
