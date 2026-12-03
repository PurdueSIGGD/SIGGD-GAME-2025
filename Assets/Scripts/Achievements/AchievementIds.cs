namespace SIGGD.Achievements
{
    /// <summary>
    /// Steam achievement API names. These must match the Steamworks partner site exactly (case sensitive).
    /// Achievements tied to a quest (Enter_A0, Encounter_Alien_Village) are set on the quest asset's
    /// "Steam Achievement" field instead, but are listed here too so the names live in one place.
    /// </summary>
    public static class AchievementIds
    {
        public const string EnterA0 = "Enter_A0";                              // quest: A0/WakeUpCrash
        public const string GlovesAcquired = "Gloves_Acquired";
        public const string TryDeepPurpleMushroom = "Try_Deep_Purple_Mushroom";
        public const string TryEveryMushroom = "Try_Every_Mushroom";
        public const string EncounterAlienVillage = "Encounter_Alien_Village"; // quest: Village/ENTER VILLAGE
        public const string StartGame = "Start_Game";
        public const string GetAllMusicBox = "Get_All_Music_Box";
        public const string CompleteGame = "Complete_Game";
    }
}
