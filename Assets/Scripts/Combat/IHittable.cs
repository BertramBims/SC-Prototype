using UnityEngine;

namespace StillCursed.Combat
{
    /// <summary>
    /// "Something a projectile can hit." The bolt only knows this interface, so guards,
    /// bells or breakable lamps can all react to a hit in their own way.
    /// </summary>
    public interface IHittable
    {
        /// <summary>React to a hit. 'hitDirection' is the way the projectile was travelling.</summary>
        void TakeHit(Vector3 hitDirection);
    }
}
