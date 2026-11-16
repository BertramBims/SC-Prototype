namespace StillCursed.Player
{
    /// <summary>
    /// What the player's legs are doing right now.
    /// Crouching, Dashing and Vaulting get added as those features are built.
    /// </summary>
    public enum PlayerMovementState
    {
        Idle,
        Walking,
        CrouchIdle,
        CrouchWalking
    }

}
