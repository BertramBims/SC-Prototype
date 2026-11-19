namespace StillCursed.Stealth
{
    /// <summary>
    /// What made a sound. Guards can react differently to each kind.
    /// Later: Distraction (thrown objects, Thaumaturgy), Door, Combat.
    /// </summary>
    public enum NoiseKind
    {
        Footstep,
        Dash,
        /// <summary>A guard shouting that he's seen an intruder. Other guards come to search.</summary>
        Alarm
    }
}