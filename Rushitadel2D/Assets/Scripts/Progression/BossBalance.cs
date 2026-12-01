namespace Rushitadel.Progression
{
    // Shared tuning values; no timer gate or invulnerable minimum battle duration.
    public static class BossBalance
    {
        public const float TargetSeconds = 120f;
        public const float PowerShotDamage = 150f;
        // Measured with real firing, four early forms and six upgraded late forms.
        // Later stages already increase hostile projectile durability and pattern pressure.
        // Early attacks have more uninterrupted firing time after the retro pattern redesign.
        public const float OpeningHealth = 15000f;
        public const float Health = 13000f;
        public const float ProjectileDamage = 6f;
        public const float LaserDamage = 10f;
        public const float ContactDamage = 8f;
        public const float MinimumLaserWarningSeconds = .85f;
        public static int PhaseFor(float health, float maximum)
        {
            // One part per million absorbs float comparison noise at exact 70% / 35%.
            float tolerance = maximum * .000001f;
            return health > maximum * .7f + tolerance ? 0 :
                health > maximum * .35f + tolerance ? 1 : 2;
        }
    }
}
