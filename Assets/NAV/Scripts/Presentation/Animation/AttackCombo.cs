using NAV.Gameplay.Combat;

namespace NAV.Presentation.Animation
{
    /// <summary>
    /// How many attack variants each style's combo has - consecutive attacks step through
    /// them in order (PlayerAnimator's AttackVariant). Must match the attack states built by
    /// NAV > Animation > Setup Player Combat Layers (it checks this table):
    ///   Unarmed:   left jab, right jab (mirrored), left hook          (Brawler punches)
    ///   OneHanded: slash right, slash left, overhead                   (Kevin 1H R/L, 2H chop)
    ///   TwoHanded: chop, chop from the other side (mirrored)           (Kevin 2H)
    ///   Polearm:   thrust, thrust other side (mirrored), overhead slam (Kevin polearm, 2H)
    ///   Shield:    shield bash, right punch                            (Kevin shield, Brawler)
    /// </summary>
    public static class AttackCombo
    {
        // The mirrored thrust drives the spear, which stays in the right hand, down to the left of
        // the target - measured 2026-12-27: 0.75 m wide of it at every distance. The plain thrust
        // plays in its place until that clip is fixed; its state stays in the controller.
        private static readonly int[] PolearmOrder = { 0, 0, 2 };

        /// <summary>Which variant the step-th attack of a combo plays (steps count up from 0).</summary>
        public static int VariantAt(WeaponAttackStyle style, int step)
        {
            int variant = step % UnityEngine.Mathf.Max(1, VariantCount(style));
            return style == WeaponAttackStyle.Polearm ? PolearmOrder[variant] : variant;
        }

        public static int VariantCount(WeaponAttackStyle style)
        {
            switch (style)
            {
                case WeaponAttackStyle.Unarmed: return 3;
                case WeaponAttackStyle.OneHanded: return 3;
                case WeaponAttackStyle.TwoHanded: return 2;
                case WeaponAttackStyle.Polearm: return 3;
                case WeaponAttackStyle.Shield: return 2;
                // Bows aren't swung - drawn and loosed (PlayerArchery, the Bow Load/Hold/Release states).
                case WeaponAttackStyle.Bow: return 0;
                default: return 1;
            }
        }
    }
}
