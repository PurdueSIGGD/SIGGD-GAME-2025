using System;
using System.Collections.Generic;
using Sirenix.Serialization;
using UnityEngine;

namespace SIGGD.Save.Modules
{
    /// <summary>
    /// Remembers which tutorial pop-ups (<see cref="TutorialTrigger"/>) the player has already seen
    /// in this run, so a pop-up never shows twice, even after a save and reload.
    /// </summary>
    /// <remarks>
    /// Lives in <see cref="SaveScope.Gameplay"/>: starting a new game clears it, and progress since
    /// the last save is lost like everything else. Callers edit the state through
    /// <see cref="MarkSeen"/>; <see cref="Capture"/> and <see cref="Apply"/> are intentional no-ops.
    /// </remarks>
    public class TutorialModule : ISaveModule
    {
        [Serializable]
        public class Data
        {
            public List<string> seenTutorials = new();
        }

        public string Key => "tutorials";
        public SaveScope Scope => SaveScope.Gameplay;
        public int Version => 1;
        public bool IsLoaded { get; private set; }

        /// <summary>The in-memory POCO. Always non-null after construction.</summary>
        public Data State { get; private set; } = new();

        public bool HasSeen(string tutorialId)
        {
            return !string.IsNullOrEmpty(tutorialId)
                && State.seenTutorials != null
                && State.seenTutorials.Contains(tutorialId);
        }

        /// <summary>Records a tutorial as shown. Written to disk on the next gameplay save.</summary>
        public void MarkSeen(string tutorialId)
        {
            if (string.IsNullOrEmpty(tutorialId)) return;
            State.seenTutorials ??= new List<string>();
            if (!State.seenTutorials.Contains(tutorialId)) State.seenTutorials.Add(tutorialId);
        }

        public void Capture() { /* no live scene target; State is edited directly by callers */ }

        public void Apply() { /* no live scene target; triggers read State directly */ }

        public byte[] Serialize() => SerializationUtility.SerializeValue(State, DataFormat.JSON);

        public void Deserialize(byte[] bytes, int version)
        {
            if (bytes == null || bytes.Length == 0)
            {
                State = new Data();
                IsLoaded = false;
                return;
            }

            try
            {
                State = SerializationUtility.DeserializeValue<Data>(bytes, DataFormat.JSON) ?? new Data();
                State.seenTutorials ??= new List<string>();
                IsLoaded = true;
            }
            catch (Exception e)
            {
                Debug.LogError($"TutorialModule: deserialize failed (v{version}), resetting to defaults: {e}");
                State = new Data();
                IsLoaded = false;
            }
        }
    }
}
