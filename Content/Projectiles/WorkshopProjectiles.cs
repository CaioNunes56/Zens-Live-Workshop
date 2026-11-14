using System.Collections.Generic;
using Terraria;

namespace ZensLiveWorkshop.Content.Projectiles
{
    /// <summary>The workshop's projectiles in the world (the interpreter and its children).</summary>
    internal static class WorkshopProjectiles
    {
        /// <summary>
        /// Kills this player's workshop projectiles in flight (Projectile.Kill, so their On death actions run as usual):
        /// after another project is opened none keeps running the old one (Plans/ProjectSaveLoad.md). Nothing in the menu.
        /// Main.ActiveProjectiles is how ExampleMod walks the live projectiles; the list is taken first since Kill
        /// deactivates them.
        /// </summary>
        public static void KillLocalPlayers()
        {
            if (Main.gameMenu)
                return;

            List<Projectile> ours = new List<Projectile>();
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == Main.myPlayer && (projectile.ModProjectile is InterpreterProjectile || projectile.ModProjectile is ChildProjectile))
                    ours.Add(projectile);
            }
            foreach (Projectile projectile in ours)
            {
                projectile.Kill();
            }
        }
    }
}
