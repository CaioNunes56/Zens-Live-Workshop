namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>The classes the workshop can make (class selection step); the member names are the user's input/output folder names.</summary>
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
