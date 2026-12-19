using UnityEngine;

namespace NAV.Editor
{
    /// <summary>
    /// What LeshyMutantSetup measured on the Leshy's baked Mutant clips (2026-12-18): the walk's and the run's
    /// ground speed, each blow's hit moment and length, the roar's length. The boss setup reads it so a rebuild
    /// keeps the clips' timings.
    /// </summary>
    public class LeshyMutantSpeeds : ScriptableObject
    {
        public float Walk = 0.9f;
        public float Run = 2.4f;
        public float SlamHit = 1f;
        public float SlamLength = 2.5f;
        public float SweepHit = 1f;
        public float SweepLength = 2.5f;
        public float PunchHit = 0.8f;
        public float PunchLength = 1.8f;
        public float RoarLength = 3f;
        // The jump attack's leap (2026-12-18, "прыгал на игрока"): Mixamo's clip carries him forward - that travel is
        // taken out of the baked clip and done by the boss. LeapCurve: clip seconds -> share of the travel (0..1);
        // LeapDistance: the whole travel (m, his size); SlamReach: how far in front of him his hands strike (m).
        public AnimationCurve LeapCurve = AnimationCurve.Linear(0.5f, 0f, 1.5f, 1f);
        public float LeapDistance = 4f;
        public float SlamReach = 1.7f;

        public const string Path = "Assets/NAV/Art/Models/Characters/Leshy/Animations/Mutant/LeshyMutantSpeeds.asset";
    }
}
