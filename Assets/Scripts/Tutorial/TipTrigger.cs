namespace StillCursed.Tutorial
{
    /// <summary>When a tutorial tip is allowed to appear.</summary>
    public enum TipTrigger
    {
        /// <summary>In its turn, as soon as the tip before it is done.</summary>
        InTurn,
        /// <summary>Standing in a bush or other hiding place.</summary>
        InHidingPlace,
        /// <summary>A bolt has been used.</summary>
        BoltSpent,
        /// <summary>Something can be used with Interact.</summary>
        NearInteractable,
        /// <summary>The papers have been taken.</summary>
        HasPapers
    }
}
