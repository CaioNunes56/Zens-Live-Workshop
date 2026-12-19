using System.Text;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.ControlPanelSettings;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// The generated twin of Workshop.StatAutomation (Plans/AutomationTracks.md): when a lane drives the splash radius,
    /// the damage or the knockback, the start of AI() (after the elapsedTicks local, before the behaviour) writes them at
    /// the projectile's age, as Projectiles.RealProjectileFacade.ApplyAutomatedStats and the previewer do. Damage and
    /// knockback keep their launch values (first AI tick) in fields. Writes nothing without such a lane.
    /// </summary>
    internal sealed class StatAutomationCodeGenerator
    {
        private const string LaunchedField = "automationLaunched";
        private const string LaunchDamageField = "launchDamage";
        private const string LaunchKnockbackField = "launchKnockBack";
        private const string Indent3 = "\t\t\t";

        private readonly ProjectileStatsSettings _projectile;
        private readonly WeaponStateSettings _weapon;

        public StatAutomationCodeGenerator(ProjectileStatsSettings projectile, WeaponStateSettings weapon)
        {
            _projectile = projectile;
            _weapon = weapon;
        }

        /// <summary>A lane drives the splash radius: the generated projectile needs its splashRadius field even when the base is 0.</summary>
        public bool AutomatesSplashRadius => StatAutomation.SplashRadiusAutomated(_projectile);

        private bool AutomatesDamage => StatAutomation.DamageAutomated(_weapon);

        private bool AutomatesKnockback => StatAutomation.KnockbackAutomated(_weapon);

        private bool KeepsLaunchValues => AutomatesDamage || AutomatesKnockback;

        /// <summary>The launch-value fields (only with a damage or knockback lane).</summary>
        public void AppendFields(StringBuilder builder)
        {
            if (!KeepsLaunchValues)
                return;

            builder.AppendLine($"\t\t// Automation lanes: the damage and knockback the projectile was shot with (first AI tick), scaled by the lanes.");
            builder.AppendLine($"\t\tprivate bool {LaunchedField};");
            builder.AppendLine($"\t\tprivate int {LaunchDamageField};");
            builder.AppendLine($"\t\tprivate float {LaunchKnockbackField};");
        }

        /// <summary>
        /// Inside AI(), after the elapsedTicks local (the caller sets the AI hook's age): the automated stats at this age.
        /// <paramref name="behavior"/> gives the enemy hold's fields (Stick to enemy), when the projectile has them.
        /// </summary>
        public void AppendUpdates(StringBuilder builder, BehaviorCodeGenerator behavior)
        {
            if (!AutomatesSplashRadius && !KeepsLaunchValues)
                return;

            builder.AppendLine($"{Indent3}// Automation lanes: the values this projectile owns, at its age (before the behaviour runs)");
            if (KeepsLaunchValues)
            {
                builder.AppendLine($"{Indent3}if (!{LaunchedField})");
                builder.AppendLine($"{Indent3}{{");
                builder.AppendLine($"{Indent3}\t{LaunchedField} = true;");
                builder.AppendLine($"{Indent3}\t{LaunchDamageField} = {GeneratedCodeConstants.ProjectileDamage};");
                builder.AppendLine($"{Indent3}\t{LaunchKnockbackField} = {GeneratedCodeConstants.ProjectileKnockBack};");
                builder.AppendLine($"{Indent3}}}");
            }

            if (AutomatesSplashRadius)
            {
                builder.AppendLine($"{Indent3}{SplashDamage.RadiusField} = {GeneratedParameterValue.Float(_projectile.Settings, ProjectileStatsSettings.SplashRadiusParameter)};");
            }

            if (AutomatesDamage)
            {
                // StatAutomation.ScaledDamage; 0 = Stick to enemy stopped the damage: it stays 0.
                ParameterSet weapon = _weapon.Settings;
                string automated = GeneratedParameterValue.Int(weapon, WeaponStateSettings.DamageParameter);
                string baseDamage = GeneratedCodeFormat.Float(weapon.GetBase(WeaponStateSettings.DamageParameter));
                string scaled = $"Math.Max({WeaponStateSettings.MinDamage}, (int)MathF.Round({LaunchDamageField} * ({automated} / {baseDamage})))";
                builder.AppendLine($"{Indent3}if ({GeneratedCodeConstants.ProjectileDamage} != 0)");
                builder.AppendLine($"{Indent3}{{");
                builder.AppendLine($"{Indent3}\t{GeneratedCodeConstants.ProjectileDamage} = {scaled};");
                builder.AppendLine($"{Indent3}}}");
                // Stuck in an enemy (only when the projectile has Stick to enemy's fields): the held damage follows the lane.
                string stuckEnemy = behavior.SharedStateField(MotionPipeline.EnemyHold, MotionPipeline.HoldEnemySlot);
                string heldDamage = behavior.SharedStateField(MotionPipeline.EnemyHold, MotionPipeline.HeldDamageSlot);
                if (stuckEnemy != null && heldDamage != null)
                {
                    builder.AppendLine($"{Indent3}else if ({stuckEnemy} != 0) // stuck in an enemy: its Splash Burst strikes still follow the damage lane");
                    builder.AppendLine($"{Indent3}{{");
                    builder.AppendLine($"{Indent3}\t{heldDamage} = {scaled};");
                    builder.AppendLine($"{Indent3}}}");
                }
            }

            if (AutomatesKnockback)
            {
                // StatAutomation.ScaledKnockback: scaled from the launch value, or the lane's value itself over a base of 0.
                ParameterSet weapon = _weapon.Settings;
                string automated = GeneratedParameterValue.Float(weapon, WeaponStateSettings.KnockbackParameter);
                float baseKnockback = weapon.GetBase(WeaponStateSettings.KnockbackParameter);
                string value = baseKnockback > 0f
                    ? $"{LaunchKnockbackField} * ({automated} / {GeneratedCodeFormat.Float(baseKnockback)})"
                    : automated;
                builder.AppendLine($"{Indent3}{GeneratedCodeConstants.ProjectileKnockBack} = {value};");
            }
            builder.AppendLine();
        }
    }
}
