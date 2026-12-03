// Steam code compiles only when Steamworks.NET is installed (its package sets STEAMWORKS_NET)
// and the target is a desktop platform. Otherwise every call below is a logged no-op.
#if STEAMWORKS_NET && !DISABLESTEAMWORKS && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX)
#define SIGGD_STEAM_ACHIEVEMENTS
#endif

using System;
using System.Collections.Generic;
using UnityEngine;
#if SIGGD_STEAM_ACHIEVEMENTS
using Steamworks;
#endif

namespace SIGGD.Achievements
{
    /// <summary>
    /// Static entry point for Steam achievements. Every method is safe to call at any time and
    /// never throws; without a working Steam connection it logs and does nothing.
    /// </summary>
    /// <remarks>
    /// If something else has already initialized Steam (for example the SteamManager on the
    /// build-stuff branch), that connection is reused and its owner keeps pumping callbacks and
    /// shutting down. Only when nobody has does this class initialize Steam and spawn a
    /// DontDestroyOnLoad object to run callbacks and shut down.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class AchievementManager : MonoBehaviour
    {
        // Ids already unlocked this session, so repeat completions don't hit StoreStats again.
        private static readonly HashSet<string> unlockedThisSession = new();

        // Reset statics for the case where domain reload on play is turned off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            unlockedThisSession.Clear();
#if SIGGD_STEAM_ACHIEVEMENTS
            initAttempted = false;
            isOwner = false;
#endif
        }

        /// <summary>Unlock the achievement with this API name and push it to Steam.</summary>
        public static void Unlock(string apiName)
        {
            if (string.IsNullOrWhiteSpace(apiName)) return;
            apiName = apiName.Trim();
            if (unlockedThisSession.Contains(apiName)) return;

#if SIGGD_STEAM_ACHIEVEMENTS
            try
            {
                if (!EnsureSteam())
                {
                    Debug.Log($"[Achievements] Steam is not available; '{apiName}' was not unlocked.");
                    return;
                }

                if (!SteamUserStats.SetAchievement(apiName))
                {
                    Debug.LogWarning($"[Achievements] Steam rejected '{apiName}'. Check that the API name is published for this App ID.");
                    return;
                }

                if (!SteamUserStats.StoreStats())
                {
                    // Not cached as unlocked, so the next completion tries again.
                    Debug.LogWarning($"[Achievements] '{apiName}' was set but StoreStats failed.");
                    return;
                }

                unlockedThisSession.Add(apiName);
                Debug.Log($"[Achievements] Unlocked '{apiName}'.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Achievements] Unlocking '{apiName}' failed: {e.Message}");
            }
#else
            Debug.Log($"[Achievements] Steamworks is not in this build; '{apiName}' was not unlocked.");
#endif
        }

        /// <summary>True if Steam reports the achievement as unlocked. False if Steam is unavailable.</summary>
        public static bool IsUnlocked(string apiName)
        {
            if (string.IsNullOrWhiteSpace(apiName)) return false;
            apiName = apiName.Trim();
            if (unlockedThisSession.Contains(apiName)) return true;

#if SIGGD_STEAM_ACHIEVEMENTS
            try
            {
                return EnsureSteam()
                    && SteamUserStats.GetAchievement(apiName, out bool achieved)
                    && achieved;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Achievements] Reading '{apiName}' failed: {e.Message}");
            }
#endif
            return false;
        }

        /// <summary>
        /// Debug only: clears every achievement AND stat for the signed-in Steam user on this
        /// App ID. Does nothing in release builds.
        /// </summary>
        public static void ResetAll()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            unlockedThisSession.Clear();
#if SIGGD_STEAM_ACHIEVEMENTS
            try
            {
                if (!EnsureSteam())
                {
                    Debug.Log("[Achievements] Steam is not available; nothing was reset.");
                    return;
                }

                bool ok = SteamUserStats.ResetAllStats(true) && SteamUserStats.StoreStats();
                Debug.Log(ok ? "[Achievements] All achievements and stats were reset." : "[Achievements] Reset failed.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Achievements] Reset failed: {e.Message}");
            }
#else
            Debug.Log("[Achievements] Steamworks is not in this build; nothing to reset.");
#endif
#endif
        }

#if SIGGD_STEAM_ACHIEVEMENTS
        private static bool initAttempted;
        private static bool isOwner;

        // After scene load, so a SteamManager created before scene load gets to initialize first.
        // An Unlock during scene load still works because it calls EnsureSteam itself.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap() => EnsureSteam();

        private static bool EnsureSteam()
        {
            bool ready = IsSteamReady();
            // Once Steam has been seen running, never init again: its owner may have shut it down on quit.
            bool firstAttempt = !initAttempted;
            initAttempted = true;
            if (ready) return true;
            if (!firstAttempt) return false;

            try
            {
                if (!SteamAPI.Init())
                {
                    Debug.Log("[Achievements] SteamAPI.Init failed (is Steam running?). Achievements are off this session.");
                    return false;
                }
            }
            catch (Exception e) // e.g. DllNotFoundException
            {
                Debug.LogWarning($"[Achievements] Could not start Steam: {e.Message}");
                return false;
            }

            isOwner = true;
            var host = new GameObject(nameof(AchievementManager));
            DontDestroyOnLoad(host);
            host.AddComponent<AchievementManager>();
            return true;
        }

        // Steamworks.NET throws if its API is used before a successful Init, by anyone.
        private static bool IsSteamReady()
        {
            try
            {
                return SteamUtils.GetAppID().m_AppId != 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void Update()
        {
            if (!isOwner) return;
            try
            {
                SteamAPI.RunCallbacks();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void OnDestroy()
        {
            if (!isOwner) return;
            isOwner = false;
            try
            {
                SteamAPI.Shutdown();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Achievements] Steam shutdown failed: {e.Message}");
            }
        }
#endif
    }
}
