using Sirenix.OdinInspector;
using System;
using UnityEngine;

/**
 * A QuestObjective represents a specific goal or task within a quest. It contains a description of the objective
 * and a flag indicating whether the objective has been completed.
 */
[CreateAssetMenu(fileName = "New Quest Objective", menuName = "Quests/Quest Objective")]
public class QuestObjective : ScriptableObject
{
    [AutoGuid, SerializeField, ReadOnly] private string guid;
    public string Guid => guid;

    [Header("Objective Description"), TextArea] public string description;
    public int maxCompletions = 1;

    [Header("Steam Achievement")]
    [Tooltip("Optional. API name of the Steam achievement to unlock the first time this completes, " +
             "e.g. ACH_FIRST_QUEST. Must match the Steamworks partner site. Leave empty for none.")]
    [SerializeField] private string steamAchievementId;

    /// <summary>Steam achievement API name, or an empty string if this quest has none.</summary>
    public string SteamAchievementId =>
        string.IsNullOrWhiteSpace(steamAchievementId) ? string.Empty : steamAchievementId.Trim();
}