using System;
using Extensions.EventBus;
using UnityEngine;

namespace SIGGD.Achievements
{
    /// <summary>
    /// Listens for quest completion broadcasts and unlocks the quest's Steam achievement, if it
    /// has one. Covers both objectives and outcomes. Needs nothing placed in a scene.
    /// </summary>
    internal static class QuestAchievementUnlocker
    {
        private static EventBinding<QuestBroadcastEvent> binding;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (binding != null) EventBus<QuestBroadcastEvent>.Deregister(binding);
            binding = new EventBinding<QuestBroadcastEvent>(OnQuestBroadcast);
            EventBus<QuestBroadcastEvent>.Register(binding);
        }

        private static void OnQuestBroadcast(QuestBroadcastEvent e)
        {
            // An exception here would stop the event bus from reaching the remaining listeners.
            try
            {
                if (e.objective == null) return;

                string achievementId = e.objective.SteamAchievementId;
                if (achievementId.Length == 0) return;

                if (e.Evaluator == null || !e.Evaluator()) return;

                // Toggleable outcomes also broadcast "true" when they are switched off, so check
                // the recorded state too. A receiver may already have turned the met condition
                // into a completion by the time this runs, so accept either.
                var instance = QuestManager.Instance.GetOrCreateInstance(e.objective);
                if (instance.conditionsMetCount < 1 && instance.totalCompletions < 1) return;

                AchievementManager.Unlock(achievementId);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }
}
