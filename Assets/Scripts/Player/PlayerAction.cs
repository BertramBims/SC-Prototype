namespace StillCursed.Player
{
    /// <summary>
    /// Exclusive things the player can be busy doing. Only one at a time.
    /// Vaulting, inteeracting, attacking and takedown get added as we build them.
    /// </summary>
    public enum PlayerAction
    {
        None,
        Dashing,
        Shooting
    }

}