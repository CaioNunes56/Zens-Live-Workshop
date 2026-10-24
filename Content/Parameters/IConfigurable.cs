namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>
    /// Something whose settings are declared as parameters (action blocks, flow nodes, trigger limits), so generic code
    /// (save/load, Tween, AI tuning, undo) can list and change them without knowing the type.
    /// </summary>
    public interface IConfigurable
    {
        ParameterSet Settings { get; }
    }
}
