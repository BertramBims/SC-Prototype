using UnityEngine;

namespace StillCursed.Interaction
{
    /// <summary>Something that can be used with the Interact button: doors now; lights and bells later.</summary>
    public interface IInteractable
    {
        /// <summary>Where you need to be close to in order to use it.</summary>
        Vector3 InteractionPoint { get; }

        /// <summary>What using it will do right now, shown next to the button prompt.</summary>
        string Prompt { get; }

        /// <summary>Use it. 'userPosition' lets it react to which side you're on.</summary>
        void Interact(Vector3 userPosition);
    }
}
