namespace StillCursed.Enemies
{
    /// <summary>
    /// What the guard is doing. Suspicious, Alert, Search and Return get added in the next sub-slices.
    /// </summary>
    public enum GuardState
    {
        Patrol,
        Suspicious,
        Alert
    }
}