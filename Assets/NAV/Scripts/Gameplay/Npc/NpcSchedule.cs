namespace NAV.Gameplay.Npc
{
    /// <summary>What a resident wants to be doing at a time of day.</summary>
    public enum NpcActivity
    {
        /// <summary>In bed (or, homeless, lying by the chief's house).</summary>
        Sleep,
        /// <summary>At their work spot.</summary>
        Work,
        /// <summary>At home, idle - mornings, evenings, rainy days, no work spot.</summary>
        Free,
    }

    /// <summary>
    /// The resident's day as pure logic (no Unity state, testable): sleep from SleepHour to
    /// WakeHour, work in the working hours (winter's are shorter), otherwise free at home; rain
    /// cancels work for those who stay home in it; without a work spot every waking hour is free.
    /// </summary>
    public static class NpcSchedule
    {
        public static NpcActivity ActivityAt(NpcDefinition definition, float hour, bool winter, bool raining, bool hasWork)
        {
            if (IsBetween(hour, definition.SleepHour, definition.WakeHour))
            {
                return NpcActivity.Sleep;
            }

            bool workHours = IsBetween(hour, definition.WorkStartHour(winter), definition.WorkEndHour(winter));
            if (workHours && hasWork && !(raining && definition.StaysHomeInRain))
            {
                return NpcActivity.Work;
            }

            return NpcActivity.Free;
        }

        /// <summary>True if hour is in [from, to), wrapping past midnight (21 -> 6).</summary>
        public static bool IsBetween(float hour, float from, float to)
        {
            return from <= to ? hour >= from && hour < to : hour >= from || hour < to;
        }
    }
}
