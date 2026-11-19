namespace StillCursed.Enemies
{
    /// <summary>What the guard is doing.</summary>
    public enum GuardState
    {
        /// <summary>Walking the route.</summary>
        Patrol,
        /// <summary>Noticed something: stares, then walks over to check.</summary>
        Suspicious,
        /// <summary>Certain: has seen the player clearly. Chases, shouts for help..</summary>
        Alert,
        /// <summary>Knows someone is around, but not where: checks points around the last known position.</summary>
        Search,
        /// <summary>Gave up: walking back to the route.</summary>
        Return
    }
}