# Pattern: A target dummy NPC kept on spots by a ModSystem (immortal, still, never despawns)

Status: VERIFIED
Changed 2026-11-13 (Plans/NewBlocks.md step 4, Q5): the dummy is no longer `immortal` (homing ignores immortal NPCs);
it refills its life in `AI` and refuses to die in `CheckDead`. That part is NOT tested in-game yet: re-test that it
never dies, shows damage numbers and is chased by homing.
Verified on: tested in-game by the user on 2026-11-11 (tModLoader 2026.9): works. Earlier note: NOT tested in-game. Written 2026-11-11 (stage mode step 4) against tModLoader 2026.9; compiles with no
warnings. Member names checked against tModLoader.dll (compiler + metadata strings), behaviour not checked.

## Use when
- Something the player's weapon must hit to show damage numbers and run on-hit hooks, that never dies or moves, and
  that homing weapons can still chase
  (the arena's stage dummies, decision 7).
- NPCs whose count and positions follow a setting (the position buttons): reconcile every tick instead of spawning on
  events.

## Don't use when
- You need vanilla's exact Target Dummy: that one is a tile (`TileID.TargetDummy`) + tile entity (`TETrainingDummy`)
  that spawns its NPC, and tile entities don't update in a subworld with `NormalUpdates = false` (TODOS arena follow-ups).

## Code
```csharp
public class StageDummy : ModNPC
{
    // Vanilla's look without shipping a .png: the placed dummy's tile sheet (the item icon was too small, 2026-11-12)
    public override string Texture => $"Terraria/Images/Tiles_{TileID.TargetDummy}";
    public override void SetStaticDefaults()           // out of the Bestiary (tested in-game 2026-11-12: works)
        => NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {   // tested in-game 2026-11-12 (works): draw the tile's cells like the tile renderer
        TileObjectData data = TileObjectData.GetTileData(TileID.TargetDummy, 0);
        Main.instance.LoadTiles(TileID.TargetDummy);                     // tile textures load on demand
        Texture2D sheet = TextureAssets.Tile[TileID.TargetDummy].Value;
        // cell (column, row): source x = column * (CoordinateWidth + CoordinatePadding), source y = sum of the rows
        // above (CoordinateHeights[r] + CoordinatePadding); drawn 16 px apart from NPC.Bottom - (Width*8, Height*16)
        return false;                                                     // skip vanilla's NPC drawing
    }
    public override void SetDefaults()
    {
        NPC.width = 32; NPC.height = 48;   // 2 x 3 tiles, like the placed vanilla dummy
        NPC.lifeMax = 1000;
        NPC.immortal = false;                          // 2026-11-13: chaseable (CanBeChasedBy is false for immortal NPCs)
        NPC.damage = 0; NPC.defense = 0; NPC.knockBackResist = 0f;
        NPC.aiStyle = -1; NPC.noGravity = true; NPC.noTileCollide = true;
        NPC.friendly = false; NPC.value = 0f; NPC.npcSlots = 0f; NPC.HitSound = SoundID.NPCHit1;
    }
    public override void AI() { NPC.velocity = Vector2.Zero; NPC.life = NPC.lifeMax; }   // refill every tick
    public override bool CheckDead() { NPC.life = NPC.lifeMax; return false; }           // a would-be death: refill, live
    public override bool CheckActive() => false;       // Terraria's despawn check never removes it
    public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;
}

public class StageDummySystem : ModSystem
{
    public override void PostUpdateNPCs()              // singleplayer + server only
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !ArenaRunning) return;
        float[] spots = ...; int type = ModContent.NPCType<StageDummy>(); int placed = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC npc = Main.npc[i];
            if (!npc.active || npc.type != type) continue;
            if (placed < spots.Length) Place(npc, spots[placed++]);
            else { npc.active = false; if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: i); }
        }
        for (; placed < spots.Length; placed++)
        {
            int index = NPC.NewNPC(new EntitySource_WorldEvent(), (int)x, (int)floorY, type);   // bottom-centre
            if (index < Main.maxNPCs) Place(Main.npc[index], spots[placed]);
        }
    }
    // Place: npc.Bottom = new Vector2(x, floorY); velocity = 0; netUpdate = true (only when it moved)
}
```

Pushable mode (2026-11-13, Plans/NewBlocks.md step 6, NOT tested in-game): the "Dummies can be pushed" checkbox
(`WorkshopValues.DummiesPushable` -> `WorkshopProject.Current.Stage.DummiesPushable`), read in `AI` every tick:
```csharp
NPC.noGravity = !pushable; NPC.noTileCollide = !pushable; NPC.knockBackResist = pushable ? 1f : 0f;
if (!pushable) { NPC.velocity = Vector2.Zero; TicksStill = 0; return; }
if (NPC.velocity.Y == 0f) { NPC.velocity.X *= 0.9f; if (Math.Abs(NPC.velocity.X) < 0.1f) NPC.velocity.X = 0f; }   // aiStyle -1 has no friction
TicksStill = NPC.velocity == Vector2.Zero ? TicksStill + 1 : 0;
// StageDummySystem: a pushable dummy is only Place()d back once TicksStill >= ArenaLayout.DummyReturnTicks (it teleports back)
```

## Why it works / undocumented details
- Gravity and tile collision for any aiStyle (IL of `NPC.UpdateNPC_Inner`): after AI it applies gravity unless
  `noGravity` and calls `UpdateCollision` unless `noTileCollide`, so toggling those fields in AI is enough.
- Reconciling every tick covers entry (fresh arena, no NPCs), position changes and anything that removed one, with no
  event plumbing. Cheap: one pass over `Main.npc` (200 slots).
- `NPC.NewNPC(source, X, Y, type)` places the NPC with its bottom-centre at (X, Y) and returns `Main.maxNPCs` when no
  slot is free (from memory of vanilla, UNVERIFIED; `Place` sets `Bottom` right after anyway).
- `netUpdate = true` makes the server send the NPC on its next update; an NPC set inactive is no longer updated, so its
  removal is sent by hand (`MessageID.SyncNPC`).
- Bestiary (tModLoader.dll IL, 2026-11-12): `NPCID.Sets.NPCBestiaryDrawOffset` is a `Dictionary<int,
  NPCBestiaryDrawModifiers>`; `BestiaryDatabaseNPCsPopulator.GetExclusions` and `ContentSamples.BestiaryHelper
  .ShouldHideBestiaryEntry` (`TryGetValue(npc.netID)` -> `.Hide`) read it. Use the parameterless constructor.
- Tile art in an NPC: `TileObjectData.GetTileData(type, style)` gives `Width`/`Height` (in tiles), `CoordinateWidth`,
  `CoordinateHeights[]` and `CoordinatePadding`, so cell sizes aren't hard-coded; a bottom cell 18 px tall reaches 2 px
  into the floor, as on a real tile.
- `immortal` (tested in-game 2026-11-12: damage numbers, never dies) was replaced on 2026-11-13: `NPC.CanBeChasedBy`
  (IL) is `active && chaseable && lifeMax > 5 && !dontTakeDamage && !friendly && !immortal`, so an immortal dummy is
  never a homing target (vanilla's Target Dummy isn't either). Now: `immortal = false`, life refilled in `AI`, and
  `ModNPC.CheckDead` (docs: "Return false to stop this NPC from being killed"; NPC.cs.patch calls
  `NPCLoader.CheckDead` inside `checkDead` before the kill) refills and returns false, so even a hit bigger than its
  life (or damage over time) can't kill it. UNVERIFIED in-game.

## Common mistakes (compile but fail in-game)
- Spawning on a multiplayer client: the server owns NPCs; the client's copy is overwritten or orphaned.
- Forgetting `CheckActive() => false`: Terraria despawns NPCs far from players / with timeLeft run out.
- Moving it from `AI()` while also setting it from the system: two sources fight; the system is the only one.
- `immortal = true` on a dummy that homing must find: `CanBeChasedBy` is false, nothing homes on it.

## Real examples in this repo
- Content/World/StageDummy.cs (`TicksStill`, pushable mode), Content/World/StageDummySystem.cs (spots from `ArenaLayout.DummySpotsWorldX`, `DummyReturnTicks`,
  the setting from `WorkshopProject.Current.Stage`).
