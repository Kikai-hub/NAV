using System;
using System.Collections.Generic;
using System.Globalization;
using NAV.Core.Save;

namespace NAV.Core.Characters
{
    public enum CharacterSex
    {
        Male = 0,
        Female = 1
    }

    /// <summary>
    /// How a character looks (2026-11-17, the character creation at the menu campfire). Indices
    /// and ids point into CharacterAppearanceCatalog (Resources) - an index past the end of its
    /// list, or an id it doesn't know, falls back to the first entry / "none", so removing an
    /// option from the catalog never breaks a profile.
    /// </summary>
    [Serializable]
    public class CharacterAppearance
    {
        public CharacterSex Sex;
        public int SkinToneIndex;
        public int HairColorIndex;
        /// <summary>CharacterAppearanceCatalog hair style id; empty = bald.</summary>
        public string HairStyleId;
        /// <summary>CharacterAppearanceCatalog beard id; empty = none (always none for women).</summary>
        public string BeardId;

        public CharacterAppearance Clone() => (CharacterAppearance)MemberwiseClone();

        /// <summary>"sex|skin|hairColour|hair|beard" - how the look travels to other players
        /// (the Photon player property NetworkSession.AppearanceKey).</summary>
        public string ToCompactString()
        {
            return string.Join("|", ((int)Sex).ToString(CultureInfo.InvariantCulture),
                SkinToneIndex.ToString(CultureInfo.InvariantCulture),
                HairColorIndex.ToString(CultureInfo.InvariantCulture),
                HairStyleId ?? string.Empty, BeardId ?? string.Empty);
        }

        /// <summary>Reads <see cref="ToCompactString"/>; null when the text isn't one.</summary>
        public static CharacterAppearance FromCompactString(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            string[] parts = text.Split('|');
            if (parts.Length < 5
                || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int sex)
                || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int skin)
                || !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hairColor))
            {
                return null;
            }

            return new CharacterAppearance
            {
                Sex = sex == 1 ? CharacterSex.Female : CharacterSex.Male,
                SkinToneIndex = skin,
                HairColorIndex = hairColor,
                HairStyleId = parts[3],
                BeardId = parts[4]
            };
        }
    }

    /// <summary>
    /// What a character carries from world to world, Valheim-style (developer 2026-11-17):
    /// inventory (equipped items are in it), what is held and worn, food, health and recipe
    /// knowledge. Same shapes as the world save's PlayerSaveData used to hold; the world keeps the
    /// rest (buildings, chests, gravestones, map, where each character stands).
    /// </summary>
    [Serializable]
    public class CharacterStateSaveData
    {
        /// <summary>False until the character has been saved from a world once - a new
        /// character starts with full health and an empty inventory.</summary>
        public bool HasState;
        public float CurrentHealth;
        public List<InventorySlotSaveData> InventorySlots = new();
        public List<ActiveFoodSaveData> ActiveFoods = new();
        /// <summary>Seconds of the rested bonus left (PlayerRest); 0 in older profiles.</summary>
        public float RestedSeconds;
        public string MainHandItemId;
        public List<string> WornArmorItemIds = new();
        public List<string> DiscoveredItemIds = new();
        public List<StationLevelSaveData> StationLevels = new();
        /// <summary>Skills and chosen perks (PlayerSkills) - travel with the character. Empty in
        /// profiles from before skills (format 1): every skill starts at 0.</summary>
        public List<SkillSaveData> Skills = new();
    }

    /// <summary>One character profile - one file in Characters/ (CharacterProfileStore), shared
    /// by every world of this player.</summary>
    [Serializable]
    public class CharacterProfile
    {
        /// <summary>CharacterProfileStore.FormatVersion this file was written with.</summary>
        public int FormatVersion;
        public string Id;
        public string Name;
        public long CreatedAtUnixSeconds;
        public long LastPlayedUnixSeconds;
        public CharacterAppearance Appearance = new();
        public CharacterStateSaveData State = new();
    }
}
