using System;
using System.Collections.Generic;
using SIGGD.Save;
using SIGGD.Save.Modules;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SIGGD.Achievements
{
    /// <summary>
    /// Progress-based achievements (mushrooms, music tapes) and a catch-up pass that unlocks anything
    /// the current save has already earned, e.g. progress made before achievements existed or while
    /// Steam was not running. Unlocking an achievement twice is harmless.
    /// </summary>
    public static class AchievementProgress
    {
        /// <summary>Mushroom types the player can find in the game. Eating all of them unlocks Try_Every_Mushroom.</summary>
        public static readonly string[] AllMushrooms = { "Blue", "DarkPurple", "Green", "Orange", "Purple", "Yellow" };

        public const int MusicBoxCount = 5;

        /// <summary>Call when the player eats a mushroom. <paramref name="type"/> is one of <see cref="AllMushrooms"/>.</summary>
        public static void RecordMushroomEaten(string type)
        {
            try
            {
                if (type == "DarkPurple") AchievementManager.Unlock(AchievementIds.TryDeepPurpleMushroom);

                var player = SaveManager.Instance?.Get<PlayerModule>();
                if (player == null) return;

                player.Data.eatenMushrooms ??= new List<string>();
                if (!player.Data.eatenMushrooms.Contains(type)) player.Data.eatenMushrooms.Add(type);
                CheckMushrooms(player.Data.eatenMushrooms);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>Call after a music box has been recorded as collected.</summary>
        public static void CheckMusicBoxes()
        {
            try
            {
                var items = SaveManager.Instance?.Get<SceneItemsModule>();
                if (items?.Data?.collectedMusicBoxes != null && items.Data.collectedMusicBoxes.Count >= MusicBoxCount)
                    AchievementManager.Unlock(AchievementIds.GetAllMusicBox);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private static void CheckMushrooms(List<string> eaten)
        {
            if (eaten == null) return;
            if (eaten.Contains("DarkPurple")) AchievementManager.Unlock(AchievementIds.TryDeepPurpleMushroom);
            foreach (var m in AllMushrooms)
                if (!eaten.Contains(m)) return;
            AchievementManager.Unlock(AchievementIds.TryEveryMushroom);
        }

        // ---- catch-up when a save is loaded ----

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            SaveManager.Instance?.WhenGameplayReady(CatchUp);
        }

        private static void CatchUp()
        {
            try
            {
                var player = SaveManager.Instance?.Get<PlayerModule>();
                if (player != null)
                {
                    if (player.HasGloves) AchievementManager.Unlock(AchievementIds.GlovesAcquired);
                    CheckMushrooms(player.Data.eatenMushrooms);
                }

                CheckMusicBoxes();

                // Quests that carry an achievement and were already completed in this save.
                var quests = QuestManager.Instance?.GetQuestInstances();
                if (quests != null)
                {
                    foreach (var pair in quests)
                    {
                        if (pair.Key == null || pair.Value == null) continue;
                        string id = pair.Key.SteamAchievementId;
                        if (id.Length == 0) continue;
                        if (pair.Value.totalCompletions > 0 || pair.Value.conditionsMetCount > 0)
                            AchievementManager.Unlock(id);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
