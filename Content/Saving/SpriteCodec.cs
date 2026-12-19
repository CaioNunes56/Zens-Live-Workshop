using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// A <see cref="ProjectileSprite"/> (the projectile's own sprite, a Transform or Wave Block's) as
    /// <c>{ "file", "sheet": [w, h], "cut": [columns, rows], "facing", "centerOfMass": { x, y }, "hitbox": [w, h] }</c>;
    /// sheet and cut only with a cut, hitbox only when the user set one. On open, an image whose size changed since the
    /// save is cut again with the same columns x rows (SpriteSheetCut.Create clamps) and the hitbox is clamped to the
    /// new frame (ProjectileHitbox.ClampTo), both reported.
    /// </summary>
    internal static class SpriteCodec
    {
        public static JObject Write(ProjectileSprite sprite, FileIdTable files)
        {
            string id = files.IdFor(sprite.TexturePath);
            JObject result = new JObject { [ProjectKeys.File] = id != null ? new JValue(id) : JValue.CreateNull() };
            if (sprite.Cut != null)
            {
                result[ProjectKeys.Sheet] = ProjectJson.Pair(sprite.Cut.SheetWidth, sprite.Cut.SheetHeight);
                result[ProjectKeys.Cut] = ProjectJson.Pair(sprite.Cut.Columns, sprite.Cut.Rows);
            }
            result[ProjectKeys.Facing] = new JValue(sprite.Facing);
            result[ProjectKeys.CenterOfMass] = ProjectJson.Vector(sprite.CenterOfMass);
            if (sprite.Hitbox is ProjectileHitbox hitbox)
                result[ProjectKeys.Hitbox] = ProjectJson.Pair(hitbox.Width, hitbox.Height);
            return result;
        }

        /// <summary>
        /// The saved sprite, or null when its file can't be found and <paramref name="keepMissingFile"/> is false (a
        /// block's sprite: as if none was chosen). The projectile's own sprite keeps the missing path (it names the file;
        /// the previewer and the export already handle a missing image).
        /// </summary>
        public static ProjectileSprite Read(JObject saved, ReadContext context, string owner, bool keepMissingFile)
        {
            string id = ProjectJson.String(saved[ProjectKeys.File]);
            string name = context.Files.NameOf(id);
            if (!context.Files.TryGet(id, out string path))
            {
                if (!keepMissingFile)
                {
                    if (id != null)
                        context.Report.Add($"{owner}: its sprite {name} can't be found, so it has none (choose another).");
                    return null;
                }
                path = context.Files.OriginalOf(id);
            }

            int imageWidth = 0;
            int imageHeight = 0;
            bool knowsSize = path != null && ProjectFiles.TryReadPngSize(path, out imageWidth, out imageHeight);

            SpriteSheetCut cut = null;
            if (ProjectJson.TryPair(saved[ProjectKeys.Sheet], out int sheetWidth, out int sheetHeight)
                && ProjectJson.TryPair(saved[ProjectKeys.Cut], out int columns, out int rows))
            {
                cut = SpriteSheetCut.Create(sheetWidth, sheetHeight, columns, rows);
                if (knowsSize && (imageWidth != sheetWidth || imageHeight != sheetHeight))
                {
                    cut = SpriteSheetCut.Create(imageWidth, imageHeight, columns, rows);
                    context.Report.Add($"{name} is now {imageWidth} x {imageHeight} px (it was {sheetWidth} x {sheetHeight}): it was cut again into {cut.Columns} x {cut.Rows} frames.");
                }
            }

            float facing = ProjectJson.Float(saved[ProjectKeys.Facing], WorkshopValues.DefaultSpriteFacing);
            Vector2 centerOfMass = ProjectJson.TryVector(saved[ProjectKeys.CenterOfMass], out Vector2 center) ? center : ProjectileSprite.FrameCenter;

            ProjectileHitbox? hitbox = null;
            if (ProjectJson.TryPair(saved[ProjectKeys.Hitbox], out int hitboxWidth, out int hitboxHeight))
            {
                ProjectileHitbox saveHitbox = new ProjectileHitbox(hitboxWidth, hitboxHeight);
                if (knowsSize)
                {
                    int frameWidth = cut != null ? cut.FrameWidth : imageWidth;
                    int frameHeight = cut != null ? cut.FrameHeight : imageHeight;
                    ProjectileHitbox clamped = saveHitbox.ClampTo(frameWidth, frameHeight);
                    if (clamped != saveHitbox)
                        context.Report.Add($"{owner}: the hitbox no longer fit {name}'s frame, it is now {clamped.Width} x {clamped.Height} px.");
                    saveHitbox = clamped;
                }
                hitbox = saveHitbox;
            }

            return new ProjectileSprite(path, cut, facing, centerOfMass, hitbox);
        }
    }
}
