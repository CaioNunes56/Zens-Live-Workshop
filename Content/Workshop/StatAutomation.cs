using System;
using ZensLiveWorkshop.Content.Workshop.ControlPanelSettings;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// Automated stats a projectile owns as its own values (Plans/AutomationTracks.md): every AI tick, before the graph
    /// walk, the host writes them from their automation lane at the projectile's age (inside an
    /// Parameters.Automation.AutomationClock):
    /// <list type="bullet">
    /// <item>the splash radius (<see cref="ProjectileStatsSettings.SplashRadius"/>) into IBehaviorProjectile.SplashRadius
    /// (generated: <c>splashRadius = ...;</c>);</item>
    /// <item>the damage (<see cref="WeaponStateSettings.Damage"/>) into Projectile.damage, as <see cref="ScaledDamage"/>: the
    /// projectile's damage at launch (the weapon's with the player's bonuses) times automated / base, so the bonuses still
    /// count; while Projectile.damage is 0 because it is stuck in an enemy (Stick to enemy), the held damage its deliberate
    /// strikes use (MotionPipeline.HeldDamageSlot) gets the value instead;</item>
    /// <item>the knockback (<see cref="WeaponStateSettings.Knockback"/>) into Projectile.knockBack, as <see cref="ScaledKnockback"/>.</item>
    /// </list>
    /// "At launch" = the projectile's values on its first AI tick. The menu previewer only has the radius (no NPCs, its
    /// Damage reads the stat directly). Hosts: Previewer.SimulatorProjectile, Projectiles.RealProjectileFacade
    /// (ApplyAutomatedStats); generated twin: CodeGeneration.GeneratedAutomation.AppendStatUpdates.
    /// </summary>
    public static class StatAutomation
    {
        public static bool SplashRadiusAutomated(ProjectileStatsSettings stats) => stats.Settings.IsAutomated(ProjectileStatsSettings.SplashRadiusParameter);

        public static bool DamageAutomated(WeaponStateSettings weapon) => weapon.Settings.IsAutomated(WeaponStateSettings.DamageParameter);

        public static bool KnockbackAutomated(WeaponStateSettings weapon) => weapon.Settings.IsAutomated(WeaponStateSettings.KnockbackParameter);

        /// <summary>
        /// The launch damage scaled by the lane: <c>Math.Max(MinDamage, (int)MathF.Round(launchDamage * (automated / (float)baseDamage)))</c>.
        /// The base is at least <see cref="WeaponStateSettings.MinDamage"/>, so never 0.
        /// </summary>
        public static int ScaledDamage(int launchDamage, int automatedDamage, int baseDamage) =>
            Math.Max(WeaponStateSettings.MinDamage, (int)MathF.Round(launchDamage * (automatedDamage / (float)baseDamage)));

        /// <summary>
        /// The launch knockback scaled by the lane (<c>launch * (automated / base)</c>), or the lane's value itself when the
        /// base is 0 (nothing to scale).
        /// </summary>
        public static float ScaledKnockback(float launchKnockback, float automatedKnockback, float baseKnockback) =>
            baseKnockback > 0f ? launchKnockback * (automatedKnockback / baseKnockback) : automatedKnockback;
    }
}
