namespace StillCursed.Stealth
{
    /// <summary>
    /// What made a sound. Guards can react differently to each kind.
    /// Later: Door, Combat.
    /// </summary>
    public enum NoiseKind
    {
        Footstep,
        Dash,
        /// <summary>A guard shouting that he's seen an intruder. Other guards come to search.</summary>
        Alarm,
        /// <summary>A sound meant to pull attention somewhere: a missed bolt, later thrown objects.</summary>
        Distraction,
        /// <summary>A downed guard hitting the floor. Guards nearby come to check.</summary>
        BodyFall
    }
}