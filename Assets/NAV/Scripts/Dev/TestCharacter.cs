using NAV.Core.Characters;
using UnityEngine;

namespace NAV.Dev
{
    /// <summary>
    /// The character automatic tests play with. They used to take the one last picked at the campfire - the developer's own:
    /// on 2026-12-28 a demo run taught it every recipe and a smoke test emptied its bag. Call Use before the world is loaded.
    /// The character picked at the campfire stays picked.
    /// </summary>
    internal static class TestCharacter
    {
        private const string Name = "AutoTest";

        /// <param name="fresh">True for a new one with nothing; false for the one an earlier run left (else a new one).</param>
        /// <param name="keep">True when another run goes on with it; else it is deleted when the game quits.</param>
        public static void Use(bool fresh, bool keep)
        {
            CharacterProfile mine = null;
            foreach (CharacterProfile profile in CharacterProfileStore.List())
            {
                if (profile.Name != Name)
                {
                    continue;
                }

                if (fresh || mine != null)
                {
                    CharacterProfileStore.Delete(profile.Id);
                }
                else
                {
                    mine = profile;
                }
            }

            mine ??= CharacterProfileStore.Create(Name, null);
            CharacterProfileStore.Current = mine;
            if (!keep)
            {
                string id = mine.Id;
                // After OnApplicationQuit, where the world is saved with its character.
                Application.quitting += () => CharacterProfileStore.Delete(id);
            }
        }
    }
}
