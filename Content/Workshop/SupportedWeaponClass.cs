namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// The classes the workshop can make; the member names are the user's input/output folder names (created on mod
    /// load, so a class only shown as an upcoming selection card, e.g. Summon, is NOT added here). Which of them the
    /// selection cards offer is the creation catalogue's business (Categories/CreationCatalog: today only Melee is
    /// active, Ranged and Magic are upcoming cards although their folders and code generation work).
    /// </summary>
    public enum SupportedWeaponClass
    {
        Melee,
        Ranged,
        Magic
    }

    public static class SupportedWeaponClassExtensions
    {
        /// <summary>The weapon's damage class for a chosen workshop class (WeaponState.Class -> Item.DamageType).</summary>
        public static WeaponClass ToWeaponClass(this SupportedWeaponClass supported) => supported switch
        {
            SupportedWeaponClass.Ranged => WeaponClass.Ranged,
            SupportedWeaponClass.Magic => WeaponClass.Magic,
            _ => WeaponClass.Melee,
        };
    }
}
