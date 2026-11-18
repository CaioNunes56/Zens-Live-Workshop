using System;
using System.Collections.Generic;
using System.Globalization;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.Behavior.Targets
{
    /// <summary>
    /// The splash area rule (Plans/BlackHole.md step 1), ONE rule in two dialects: <see cref="Strike"/> for the runner side
    /// (in-world interpreter; the menu has no NPCs) and <see cref="Helper"/>, the generated <c>SplashAround</c> method. Every
    /// enemy whose hitbox reaches into the circle of the projectile's <see cref="IBehaviorProjectile.SplashRadius"/>
    /// around its centre (the nearest point of the enemy's rectangle within the radius), except the one just hit, takes
    /// splash damage: <c>NPC.SimpleStrikeNPC</c> (CalculateHitInfo + StrikeNPC, then SendStrikeNPC in multiplayer:
    /// tModLoader.dll IL and NPC.cs.patch docs), no crit, the projectile's knockback, pushed away from the projectile's
    /// centre. Triggered from On hit NPC today (the host calls it before the event's actions); a later block can call the
    /// same rule (step 2). See the enemy-effects pattern.
    /// </summary>
    public static class SplashDamage
    {
        /// <summary>The generated helper's name (also its de-duplication key and a reserved name).</summary>
        public const string HelperMethod = "SplashAround";

        /// <summary>The generated field holding the projectile's splash radius (IBehaviorProjectile.SplashRadius).</summary>
        public const string RadiusField = "splashRadius";

        /// <summary>A splash always deals at least this much (a share of a tiny hit still hurts).</summary>
        public const int MinSplashDamage = 1;

        /// <summary>Percentages are whole numbers: shares are divided by this.</summary>
        private const int PercentPerUnit = 100;

        /// <summary>
        /// The splash damage for one enemy (the same int / float arithmetic as the generated helper): Full = the hit's
        /// damage; Part of the hit = percent of it; Falls off = full at the centre down to percent at the edge, linear on
        /// <paramref name="distance"/> (to the enemy's hitbox) over <paramref name="radius"/>. At least <see cref="MinSplashDamage"/>.
        /// </summary>
        public static int DamageAt(SplashDamageStyle style, int percent, int hitDamage, float distance, float radius)
        {
            switch (style)
            {
                case SplashDamageStyle.PartOfHit:
                    return Math.Max(MinSplashDamage, hitDamage * percent / PercentPerUnit);
                case SplashDamageStyle.FallsOff:
                    float edgeFraction = percent / (float)PercentPerUnit;
                    float fraction = 1f - (1f - edgeFraction) * Math.Clamp(distance / radius, 0f, 1f);
                    return Math.Max(MinSplashDamage, (int)(hitDamage * fraction));
                case SplashDamageStyle.Full:
                default:
                    return hitDamage;
            }
        }

        /// <summary>
        /// Runner side: splashes every enemy in the projectile's circle but <paramref name="hitEnemy"/>, with
        /// <paramref name="hitDamage"/> (OnHitNPC's <c>hit.SourceDamage</c>: the hit's damage before the target's defense,
        /// tModLoader's doc: "use this to trigger effects which ... also deal damage"). Owner's machine only (the strike is
        /// sent by SimpleStrikeNPC); nothing without a radius.
        /// </summary>
        public static void Strike(IBehaviorProjectile projectile, SplashDamageStyle style, int percent, int hitEnemy, int hitDamage)
        {
            float radius = projectile.SplashRadius;
            IBehaviorWorld world = projectile.World;
            if (radius <= 0f || !world.IsOwnerMachine)
                return;

            // "Show damage area": the area flashes (visual only; the generated code has none).
            world.FlashDamageArea(projectile.Center, radius);

            foreach (int enemy in world.EnemiesTouchingCircle(projectile.Center, radius))
            {
                if (enemy == hitEnemy || !world.TryGetEnemyCenter(enemy, out Microsoft.Xna.Framework.Vector2 enemyCenter))
                    continue;

                float distance = world.DistanceToEnemyHitbox(enemy, projectile.Center);
                int hitDirection = enemyCenter.X < projectile.Center.X ? -1 : 1;
                world.StrikeEnemy(enemy, DamageAt(style, percent, hitDamage, distance, radius), hitDirection);
            }
        }

        /// <summary>
        /// The generated <c>SplashAround(NPC hitTarget, int hitDamage)</c> method for the given style and percent (baked in;
        /// the radius is the projectile's field). <c>hitTarget</c> may be null (Splash Burst outside a hit, also when it repeats on the timeline:
        /// nobody is left out). Line for line <see cref="Strike"/> and Projectiles.RealWorld's members.
        /// </summary>
        public static GeneratedHelper Helper(SplashDamageStyle style, int percent) => Helper(style, percent, PercentIsArgument);

        /// <summary>
        /// Whether the generated SplashAround takes the percent as a third argument: when an automation lane drives it, each
        /// call passes the lane's value at its hook's age (OnKill included). Otherwise it is baked in, as before.
        /// </summary>
        public static bool PercentIsArgument =>
            GeneratedParameterValue.IsAutomated(WorkshopProject.Current.Projectile.StatSettings, ProjectileStatsSettings.SplashPercentParameter);

        /// <summary>The arguments of a generated SplashAround call: <c>hitTarget, hitDamage</c>, plus the percent when it is an argument.</summary>
        public static string CallArguments(string hitTarget, string hitDamage) =>
            PercentIsArgument
                ? $"{hitTarget}, {hitDamage}, {GeneratedParameterValue.Int(WorkshopProject.Current.Projectile.StatSettings, ProjectileStatsSettings.SplashPercentParameter)}"
                : $"{hitTarget}, {hitDamage}";

        private const string PercentArgument = "splashPercent";

        private static GeneratedHelper Helper(SplashDamageStyle style, int percent, bool percentArgument)
        {
            string percentText = percentArgument ? PercentArgument : percent.ToString(CultureInfo.InvariantCulture);
            string damage = style switch
            {
                SplashDamageStyle.PartOfHit => $"Math.Max({MinSplashDamage}, hitDamage * {percentText} / {PercentPerUnit})",
                SplashDamageStyle.FallsOff => $"Math.Max({MinSplashDamage}, (int)(hitDamage * (1f - (1f - {percentText} / (float){PercentPerUnit}) * Math.Clamp(distance / {RadiusField}, 0f, 1f))))",
                _ => "hitDamage",
            };
            string styleText = style switch
            {
                SplashDamageStyle.PartOfHit => percentArgument ? "the automated percentage of the hit" : $"{percentText}% of the hit",
                SplashDamageStyle.FallsOff => percentArgument ? "full at the centre, the automated percentage at the edge" : $"full at the centre, {percentText}% at the edge",
                _ => "the hit's damage",
            };

            List<string> lines = new List<string>
            {
                "",
                $"\t\t/// <summary>Splash damage ({styleText}) on every other enemy whose hitbox reaches into the {RadiusField} circle (owner only;",
                "\t\t/// SimpleStrikeNPC also sends the strike in multiplayer).</summary>",
                percentArgument ? $"\t\tprivate void {HelperMethod}(NPC hitTarget, int hitDamage, int {PercentArgument})" : $"\t\tprivate void {HelperMethod}(NPC hitTarget, int hitDamage)",
                "\t\t{",
                $"\t\t\tif ({RadiusField} <= 0f || !({GeneratedCodeConstants.ProjectileOwnedByThisMachine}))",
                "\t\t\t\treturn;",
                "",
                $"\t\t\tfloat radiusSquared = {RadiusField} * {RadiusField};",
                $"\t\t\tforeach (NPC npc in {GeneratedCodeConstants.MainActiveNPCs})",
                "\t\t\t{",
                $"\t\t\t\tif (npc.friendly || npc.lifeMax <= {GeneratedCodeConstants.CritterLifeMax} || npc.dontTakeDamage)",
                "\t\t\t\t\tcontinue;",
                $"\t\t\t\tVector2 nearestPoint = Vector2.Clamp({GeneratedCodeConstants.ProjectileCenter}, npc.position, npc.position + npc.Size);",
                $"\t\t\t\tfloat distanceSquared = Vector2.DistanceSquared(nearestPoint, {GeneratedCodeConstants.ProjectileCenter});",
                "\t\t\t\tif (distanceSquared > radiusSquared || (hitTarget != null && npc.whoAmI == hitTarget.whoAmI))",
                "\t\t\t\t\tcontinue;",
                "",
                "\t\t\t\tfloat distance = MathF.Sqrt(distanceSquared);",
                $"\t\t\t\tint hitDirection = npc.Center.X < {GeneratedCodeConstants.ProjectileCenter}.X ? -1 : 1;",
                $"\t\t\t\tnpc.{GeneratedCodeConstants.NpcSimpleStrikeNPC}({damage}, hitDirection, false, {GeneratedCodeConstants.ProjectileKnockBack}, {GeneratedCodeConstants.ProjectileDamageType});",
                "\t\t\t}",
                "\t\t}",
                "",
            };
            return new GeneratedHelper(HelperMethod, string.Join("\n", lines));
        }
    }
}
