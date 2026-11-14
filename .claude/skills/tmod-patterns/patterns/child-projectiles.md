# Pattern: Child projectiles (a block spawns another projectile)

Status: DRAFT
Verified on: NOT tested in-game (and not in multiplayer). Built 2026-11-14 (Plans/EffectBlocks.md), compiles on
tModLoader TML_2026_09. Headless (scratchpad `wavecheck`): the generated parent + child classes compile with Roslyn
against tModLoader.dll; each compiled child runs next to the previewer's PreviewChild with 0 differences in lifetime,
radius, opacity, animation frame and Colliding over a grid of 549 enemy hitboxes; the runner's spawn values (automated
ones at the projectile's age) are checked; a weapon without a Wave Block exports byte-identical (gencheck).

## Use when
- A block (or later the after-death timeline / a Spawn projectile block) creates another projectile: the Wave Block's
  ring today (Plans/EffectBlocks.md items 2, 2b, 3 plug in the same way).
- You need the child to know, on every machine, which spawner it belongs to and the values decided when it was spawned.

## Don't use when
- A visual with no damage that needs no projectile: particles / screen shake go through `IBehaviorWorld` directly
  (behavior-world.md). The user's rule: an effect that can hurt is always a real projectile.
- Hurting enemies around the projectile at once (no projectile): the splash area (`Targets.SplashDamage`, enemy-effects.md).
- The child's hit shape (ring band, Colliding, hit direction, once per NPC): custom-collision.md.

## Code
```csharp
// 1. The spawner (Content/ActionBlocks/Blocks/WaveBlock.cs): an IChildSpawner block. Owner's machine only.
public override void ExecuteBehavior(IBehaviorProjectile projectile)
{
    if (!projectile.World.IsOwnerMachine) return;                       // AI/OnTileCollide/OnKill run everywhere
    int damage = DealsDamage ? Math.Max(1, MotionPipeline.StrikeDamage(projectile) * DamagePercent / 100) : 0;
    float knockback = DealsDamage ? projectile.Knockback * KnockbackPercent / 100 : 0f;
    projectile.World.SpawnChild(new ChildSpawn(this, projectile.Center, Vector2.Zero, damage, knockback,
        <AI0>, <AI1>, <AI2>));                                           // per-spawn values, read now (automation clock)
}
public ChildBehavior CreateChild() => new <RingWave>(new <RingWaveSettings> { /* fixed settings, as they are now */ });

// 2. World: RealWorld.SpawnChild (Content/Projectiles/RealWorld.cs)
Projectile.NewProjectile(new ChildSpawnSource(_projectile, spawn.Spawner), spawn.Center, spawn.Velocity,
    ModContent.ProjectileType<ChildProjectile>(), spawn.Damage, spawn.Knockback, _projectile.owner, spawn.Ai0, spawn.Ai1, spawn.Ai2);

// 3. World host: ChildProjectile (one ModProjectile type for every interpreted child)
public override void OnSpawn(IEntitySource source)                     // spawning machine only, BEFORE the sync packet
{
    if (source is ChildSpawnSource child) _spawner = child.Spawner;
    if (source is EntitySource_Parent { Entity: Projectile parent }) Projectile.DamageType = parent.DamageType;
}
public override void AI()
{
    if (_behavior == null && !TryStart()) { Projectile.Kill(); return; }   // first tick: spawner (own or by index), timeLeft = lifetime
    Projectile.velocity = Vector2.Zero;
    _behavior.Tick(_body);
}
public override void SendExtraAI(BinaryWriter writer) =>
    writer.Write(_spawner != null ? ChildSpawners.IndexOf(Graph, _spawner) : _spawnerIndex);
public override void ReceiveExtraAI(BinaryReader reader) => _spawnerIndex = reader.ReadInt32();

// 4. Menu host: PreviewWorld.SpawnChild -> PreviewChildren.Add; PlayerPreviewer steps them after the projectiles
//    (_children.Step() in the fixed loop) and draws them (_children.Draw(...), DrawDamageBands with "Show damage area").

// 5. Export: ProjectileExportPlan.Children names one class per spawner ("{ProjectileClass}Wave{n}", sets
//    WaveBlock.ExportClassName); ChildCodeGenerator.SaveAll writes "<Class>.cs" + "<Class>.png"; the parent's statement:
if (Projectile.owner == Main.myPlayer)
{
    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
        ModContent.ProjectileType<MySwordWave1>(), Math.Max(1, Projectile.damage * 50 / 100), Projectile.knockBack * 100 / 100f,
        Projectile.owner, 16f, 160f, 30);                                // ai0..ai2 through Code(parameter)
}
```

## Why it works / undocumented details
- **NewProjectile's order** (tModLoader.dll IL of `Projectile.NewProjectile`, Projectile.cs.patch:672): first free slot
  from index 0 (`FindOldestProjectile` when full) -> `SetDefaults(Type)` -> position, velocity, owner, `ai[0..2]` ->
  ... -> `ApplyStatsFromSource(source)` -> `ProjectileLoader.OnSpawn` -> `NetMessage.SendData(27)` on the owner. So:
  ai[] is NOT set yet in SetDefaults (read it on the first AI tick), and whatever OnSpawn stores is already in the
  creation packet's `SendExtraAI` (ExampleMod `Common/GlobalProjectiles/ExampleProjectileNetSync.cs` does the same).
- **Receiving machines** (state-slots.md): message 27 creates the projectile with `SetDefaults`, then position, velocity,
  ai[], `ReceiveExtraAI`. timeLeft isn't sent: each machine sets it on its own first AI tick (the age counts from there).
- **Which spawner:** `ChildSpawners.InRunOrder(graph)` = connected `IChildSpawner` actions in `LinksInRunOrder()` order;
  its index is sent (an int, -1 = none). Both machines must run the same graph (the project isn't synced yet); an index
  that doesn't resolve kills the child quietly (no exception, no read underflow: exactly one int is written and read).
- **Values decided at spawn** go in ai[0..2] (synced by vanilla, the same layout the generated child reads), so an
  automated setting is read once, at the parent's age when it spawns, through the runner's `AutomationClock`. Settings
  that can't change per spawn are copied by `CreateChild()` (and are constants in the generated class); they are
  `Automatable = false` because the export has no more ai slots.
- **EntitySource_Parent** (public, unsealed, `(Entity, string context = null)`, EntitySource_Parent.cs.patch):
  `ChildSpawnSource` subclasses it, so `ApplyStatsFromSource` adds the parent projectile's `CritChance` and
  `ArmorPenetration` to the child (Projectile.TML.cs:146-160: waves can crit like the projectile) and other mods still see
  a parent source. The generated child uses `Projectile.GetSource_FromThis()` (= `new EntitySource_Parent(this)`).
- **Damage class:** not set by NewProjectile; copied from the parent in OnSpawn (owner only: only the owner's hits count).
- **Slot order:** `Main.projectile` updates in index order, so a child in a higher slot than its parent runs its first AI
  the same tick, a lower one the next tick. The menu always starts it on the next tick (`PreviewChildren._spawned`):
  the world may differ by one tick.
- **Children outlive their parent** (On death spawns them from OnKill: ExampleExplosive.OnKill spawns children there,
  owner only). They don't run the parent's On hit NPC actions or its splash area: their hits are their own.

- **This mod's textures in drawing code** (`Utilities/ChildTextures`): `Asset<T>.Value` returns the default (null) until
  the asset has loaded (ReLogic IL of `Asset<T>.get_Value`), so the ring segment is requested once with
  `ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad)` (ExampleMod CornerElement), from the main thread.

## Common mistakes (compile but fail in-game)
- Spawning on every machine (AI and OnKill run everywhere): one child per client. Check `World.IsOwnerMachine`.
- Reading ai[] in SetDefaults: it is still 0 there (NewProjectile sets it after; message 27 too).
- Setting fields on the child after `NewProjectile` returns: the creation packet is already sent (ExampleExplosive's
  comment); put them in ai[] or in OnSpawn (which runs before the send).
- Keeping the spawner block in a static or reading it live every tick: an edit replaces the block instance; the
  behaviour copies the settings at spawn (`CreateChild`).
- A different number of values in SendExtraAI and ReceiveExtraAI: ProjectileLoader logs a read underflow.
- Headless harnesses: FNA can't decode images (an own sprite is never "readable": build the ExportChild by hand), and an
  unregistered compiled ModProjectile has `Type` 0 (`Main.projFrames[0]` is 0: set it before calling AI).

## Real examples in this repo
- Content/Behavior/Children/ (IChildSpawner, ChildSpawn, ChildBehavior, IChildBody, IChildCanvas, ChildSpawners,
  RingWave, WaveRing)
- Content/ActionBlocks/Blocks/WaveBlock.cs (the spawner, its config section, the spawn statement)
- Content/Projectiles/ChildProjectile.cs, ChildSpawnSource.cs, RealChildBody.cs, RealWorld.cs (`SpawnChild`)
- Content/Previewer/PreviewChildren.cs, PreviewChild.cs, PreviewWorld.cs, PlayerPreviewer.cs
- Content/CodeGeneration/ChildCodeGenerator.cs, ProjectileExportPlan.cs (`ExportChild`, `Children`), WeaponCompiler.cs (`ExportWeapon`)
