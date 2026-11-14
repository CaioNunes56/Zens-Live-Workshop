using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Constants used by the normal terraria Item class to set the mod item's properties
    /// Exists to maintain the weaponcompiler scalable by centralizing all the values here. If for any reason an update changes the name of a property, we only need to update the values here
    /// </summary>
    public static class GeneratedCodeConstants
    {
        public const string ModItemDamage = "Item.damage";
        public const string ModItemKnockback = "Item.knockBack";
        public const string ModItemUseTime = "Item.useTime";
        public const string ModItemCrit = "Item.crit";
        public const string ModItemDamageType = "Item.DamageType";
        public const string ModItemUseStyle = "Item.useStyle";
        public const string ModItemUseAnimation = "Item.useAnimation";
        public const string ModItemWidth = "Item.width";
        public const string ModItemHeight = "Item.height";
        public const string ModItemValue = "Item.value";
        public const string ModItemRarity = "Item.rare";
        public const string ModItemUseSound = "Item.UseSound";
        public const string ModItemUseShoot = "Item.shoot";
        /// <summary>Enemies the projectile hits before dying, -1 = infinite (tModLoader.xml docs of Projectile.penetrate).</summary>
        public const string ProjectilePenetrate = "Projectile.penetrate";
        /// <summary>The projectile keeps its own immunity timer per NPC (tModLoader.xml docs, ExamplePiercingProjectile).</summary>
        public const string ProjectileUsesLocalNPCImmunity = "Projectile.usesLocalNPCImmunity";
        /// <summary>Ticks before it may hit the same NPC again; -1 = only once (tModLoader.xml docs).</summary>
        public const string ProjectileLocalNPCHitCooldown = "Projectile.localNPCHitCooldown";
        public const string ModItemAutoReuse = "Item.autoReuse";
        public const string ModItemNoMelee = "Item.noMelee";
        public const string ModItemScale = "Item.scale";
        /// <summary>The ID class whose fields name the rarities (Item.rare = ItemRarityID.Green); Workshop.WeaponRarity's members share its field names.</summary>
        public const string ItemRarityIdClass = "ItemRarityID";
        /// <summary>Item.value from a sell price: <c>Item.sellPrice(platinum, gold, silver, copper)</c> (tModLoader.xml docs).</summary>
        public const string ItemSellPriceMethod = "Item.sellPrice";
        /// <summary>
        /// Launch speed of the shot, in pixels per tick. Terraria builds the projectile's starting velocity from it
        /// (tModLoader's Player.ItemCheck_Shoot: <c>float speed = sItem.shootSpeed;</c>, divided by inverseMeleeSpeed for
        /// melee items); ExampleMod's ExampleGun sets it the same way ("measured in pixels per frame").
        /// </summary>
        public const string ModItemShootSpeed = "Item.shootSpeed";

        public const string ProjectileCenter = "Projectile.Center";
        public const string ProjectilePosition = "Projectile.position";
        /// <summary>
        /// ModProjectile.Texture: the projectile's asset path ("Mod/Folder/ClassName", tModLoader's default from the class's
        /// namespace and name). Exported extra assets (Transform textures, Sound Block files) sit next to it, so the
        /// generated code requests them as Texture + suffix without knowing the user's mod name.
        /// </summary>
        public const string ModProjectileTexture = "Texture";
        /// <summary>Center of the player who shot the projectile (Projectile.owner is that player's index in Main.player).</summary>
        public const string ProjectileOwnerCenter = "Main.player[Projectile.owner].Center";
        public const string ProjectileKillCall = "Projectile.Kill()";
        /// <summary>Set to true after changing a projectile's position outside its normal motion, so multiplayer clients resync it.</summary>
        public const string ProjectileNetUpdate = "Projectile.netUpdate";
        /// <summary>
        /// Ticks since spawn as an expression that works in every hook (AI's elapsedTicks local only exists in AI()):
        /// the generated LifeTime constant (the starting Projectile.timeLeft) minus the ticks left. Except in OnKill:
        /// <see cref="ElapsedTicksInOnKill"/> (conditions get the right one through BehaviorCondition.ElapsedTicksExpression).
        /// </summary>
        public const string ElapsedTicksInAnyHook = "(LifeTime - Projectile.timeLeft)";

        /// <summary>
        /// Name of the parameter of <see cref="ModProjectileOnTileCollideSignature"/>: the velocity from before the
        /// tile collision changed it. Impact blocks read it in their generated code.
        /// </summary>
        public const string OnTileCollideOldVelocityParameter = "oldVelocity";

        /// <summary>
        /// tModLoader hook called when the projectile collides with a tile. Return true = vanilla handling
        /// (normally kills the projectile), false = it stays alive. Signature from
        /// tModLoader's ModProjectile.cs (<c>public virtual bool OnTileCollide(Vector2 oldVelocity)</c>).
        /// </summary>
        /// <summary>
        /// tModLoader hook to draw the projectile manually: return false to skip the default drawing. Signature from
        /// tModLoader's ModProjectile.cs (<c>public virtual bool PreDraw(ref Color lightColor)</c>), used the same way
        /// in ExampleMod's ExampleAdvancedAnimatedProjectile.
        /// </summary>
        public const string ModProjectilePreDrawSignature = "public override bool PreDraw(ref Color lightColor)";

        /// <summary>
        /// tModLoader hook called when the projectile hits an NPC (only on the projectile owner's side). Signature from
        /// tModLoader's ModProjectile.cs (<c>public virtual void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)</c>).
        /// </summary>
        public const string ModProjectileOnHitNPCSignature = "public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)";

        /// <summary>
        /// tModLoader hook called when the projectile is killed, for any reason. Signature from tModLoader's
        /// ModProjectile.cs (<c>public virtual void OnKill(int timeLeft)</c>), overridden the same way in ExampleMod's ExampleBullet.
        /// </summary>
        public const string ModProjectileOnKillSignature = "public override void OnKill(int " + OnKillTimeLeftParameter + ")";

        /// <summary>Name of OnKill's parameter: the ticks the projectile had left when it was killed.</summary>
        public const string OnKillTimeLeftParameter = "timeLeft";

        /// <summary>
        /// Ticks since spawn inside OnKill. Projectile.Kill sets Projectile.timeLeft to 0 BEFORE it calls OnKill, so
        /// <see cref="ElapsedTicksInAnyHook"/> would always give the full lifetime there; OnKill's parameter holds the value
        /// from before (the in-world interpreter takes the age the same way, RealProjectileFacade.MarkKilled).
        /// </summary>
        public const string ElapsedTicksInOnKill = "(LifeTime - " + OnKillTimeLeftParameter + ")";

        public const string ModProjectileOnTileCollideSignature = "public override bool OnTileCollide(Vector2 " + OnTileCollideOldVelocityParameter + ")";

        /// <summary>
        /// tModLoader hook writing a projectile's extra state into every SyncProjectile message (on creation, and when
        /// the owner set Projectile.netUpdate). Signature from tModLoader's ModProjectile.cs
        /// (<c>public virtual void SendExtraAI(BinaryWriter writer)</c>), overridden the same way in ExampleMod's
        /// ExampleBobber and ExampleLastPrismBeam. Needs <c>using System.IO;</c>.
        /// </summary>
        public const string ModProjectileSendExtraAISignature = "public override void SendExtraAI(BinaryWriter writer)";

        /// <summary>
        /// tModLoader hook reading what <see cref="ModProjectileSendExtraAISignature"/> wrote, in the same order, on the
        /// machines receiving the message. Signature from tModLoader's ModProjectile.cs
        /// (<c>public virtual void ReceiveExtraAI(BinaryReader reader)</c>).
        /// </summary>
        public const string ModProjectileReceiveExtraAISignature = "public override void ReceiveExtraAI(BinaryReader reader)";

        // --- World effects (Plans/NewBlocks.md step 3: ParticlesBlock, ScreenShakeBlock; IBehaviorWorld's Terraria members) ---

        /// <summary>True on a dedicated server: no graphics and no camera, so dust and shakes are skipped (a static field of Main, tModLoader.dll).</summary>
        public const string MainDedicatedServer = "Main.dedServ";
        /// <summary>
        /// One particle: <c>Dust.NewDustPerfect(Vector2 Position, int Type, Vector2? Velocity = null, int Alpha = 0, Color
        /// newColor = default, float Scale = 1f)</c> (tModLoader.dll metadata; Dust.cs.patch), returns the Dust.
        /// </summary>
        public const string DustNewDustPerfect = "Dust.NewDustPerfect";
        /// <summary>The Dust field that turns its gravity off (ExampleMod's ExampleJavelinProjectile sets it).</summary>
        public const string DustNoGravityField = "noGravity";
        /// <summary>The class whose constant fields name the vanilla dust types (DustID.Torch = 6...); needs <see cref="TerrariaIdNamespace"/>.</summary>
        public const string DustIdClass = "DustID";
        public const string TerrariaIdNamespace = "Terraria.ID";
        /// <summary>The game camera's modifier stack (a field of Main, of type CameraModifierStack); ExampleMod MinionBossBody adds its shake here.</summary>
        public const string MainCameraModifiersAdd = "Main.instance.CameraModifiers.Add";
        /// <summary>
        /// A screen shake: <c>new PunchCameraModifier(Vector2 startPosition, Vector2 direction, float strength, float
        /// vibrationCyclesPerSecond, int frames, float distanceFalloff = -1f, string uniqueIdentity = null)</c> (parameter names
        /// from tModLoader.dll metadata; ExampleMod MinionBossBody passes them in this order). Needs <see cref="CameraModifiersNamespace"/>.
        /// </summary>
        public const string PunchCameraModifierClass = "PunchCameraModifier";
        public const string CameraModifiersNamespace = "Terraria.Graphics.CameraModifiers";
        /// <summary>ModType.FullName ("Mod/ClassName"): the shake's unique identity, so a new shake replaces the projectile type's running one (CameraModifierStack.Add).</summary>
        public const string ModTypeFullName = "FullName";

        // --- Targets (Plans/NewBlocks.md step 4: Behavior.Targets.TargetSelector; IBehaviorWorld's target members) ---

        /// <summary>True on the projectile owner's machine (Projectile.owner is a player index, Main.myPlayer this machine's; tModLoader.dll).</summary>
        public const string ProjectileOwnedByThisMachine = "Projectile.owner == Main.myPlayer";
        /// <summary>This machine's cursor in world pixels (a static property of Main, tModLoader.dll: MouseScreen + screenPosition).</summary>
        public const string MainMouseWorld = "Main.MouseWorld";
        /// <summary>The owner holds the use button this tick (Player.controlUseItem, a public bool field; tModLoader.dll). Only meaningful on the owner's machine.</summary>
        public const string ProjectileOwnerControlUseItem = "Main.player[Projectile.owner].controlUseItem";
        /// <summary>The active NPCs, for foreach (a static property of Main, ActiveEntityIterator&lt;NPC&gt;; ExampleHomingProjectile loops over it).</summary>
        public const string MainActiveNPCs = "Main.ActiveNPCs";
        /// <summary>Line of sight between two boxes: <c>Collision.CanHit(Vector2, int, int, Vector2, int, int)</c> (tModLoader.dll; ExampleHomingProjectile).</summary>
        public const string CollisionCanHit = "Collision.CanHit";

        // --- Hits and enemies (Plans/NewBlocks.md step 5: DebuffBlock, LifestealBlock; Behavior.Targets.EnemyScope) ---

        /// <summary>The class whose constant fields name the vanilla buffs (BuffID.OnFire = 24...); needs <see cref="TerrariaIdNamespace"/>.</summary>
        public const string BuffIdClass = "BuffID";
        /// <summary>
        /// <c>Player.Heal(int amount)</c> on the owner (tModLoader.dll IL: statLife += amount, HealEffect shows the green
        /// number, capped at statLifeMax2).
        /// </summary>
        public const string ProjectileOwnerHeal = "Main.player[Projectile.owner].Heal";
        /// <summary>The damage OnHitNPC's hit did (its third parameter, <see cref="ModProjectileOnHitNPCSignature"/>).</summary>
        public const string OnHitNPCDamageDoneParameter = "damageDone";
        /// <summary>How much of a push or knockback an NPC takes (a public float field of NPC: 0 = none, 1 = all; tModLoader.dll).</summary>
        public const string NpcKnockBackResistField = "knockBackResist";
        /// <summary>The NPC OnHitNPC's hit landed on (its first parameter, <see cref="ModProjectileOnHitNPCSignature"/>).</summary>
        public const string OnHitNPCTargetParameter = "target";
        /// <summary>The damage the projectile deals (a public int field of Projectile; 0 = no more hits, ExampleJavelinProjectile).</summary>
        public const string ProjectileDamage = "Projectile.damage";
        /// <summary>Whether the projectile collides with tiles (a public bool field of Projectile; ExampleJavelinProjectile turns it off when it sticks).</summary>
        public const string ProjectileTileCollide = "Projectile.tileCollide";

        // --- Splash area (Plans/BlackHole.md step 1: Behavior.Targets.SplashDamage) ---

        /// <summary>
        /// <c>NPC.SimpleStrikeNPC(int damage, int hitDirection, bool crit = false, float knockBack = 0f, DamageClass damageType
        /// = null, ...)</c>: CalculateHitInfo + StrikeNPC, then NetMessage.SendStrikeNPC in multiplayer (tModLoader.dll IL;
        /// NPC.cs.patch docs). Returns the life lost.
        /// </summary>
        public const string NpcSimpleStrikeNPC = "SimpleStrikeNPC";
        /// <summary>The projectile's knockback (a public float field of Projectile, set from the weapon when it is shot).</summary>
        public const string ProjectileKnockBack = "Projectile.knockBack";
        /// <summary>The projectile's damage class (a DamageClass property of Projectile).</summary>
        public const string ProjectileDamageType = "Projectile.DamageType";
        /// <summary>OnHitNPC's hit damage before the target's defense (NPC.HitInfo.SourceDamage, an int property; the docs recommend it for effects that deal damage).</summary>
        public const string OnHitNPCSourceDamage = "hit.SourceDamage";
        /// <summary>Vanilla's "not a critter" rule (lifeMax must be above this; ExampleHomingProjectile, NPC.CanBeChasedBy).</summary>
        public const int CritterLifeMax = 5;

        // --- Child projectiles (Plans/EffectBlocks.md; tModLoader.dll reflection + Projectile.cs.patch:672) ---

        /// <summary>
        /// <c>Projectile.NewProjectile(IEntitySource, Vector2 position, Vector2 velocity, int Type, int Damage, float KnockBack,
        /// int Owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)</c>: returns the new projectile's index.
        /// </summary>
        public const string ProjectileNewProjectile = "Projectile.NewProjectile";
        /// <summary><c>Entity.GetSource_FromThis()</c>: an EntitySource_Parent with the projectile (Entity.TML.Sources.cs).</summary>
        public const string ProjectileSourceFromThis = "Projectile.GetSource_FromThis()";
    }
}
