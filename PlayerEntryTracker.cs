using System.Collections.Generic;

namespace Moonforged.Bells
{
    internal sealed class PlayerEntryTracker
    {
        public const float RadiusMeters = 50f;
        public const int StrikesPerEntry = 3;

        private readonly Dictionary<long, bool> wasInside = new Dictionary<long, bool>();

        // Feed one authoritative, valid position per connected player.
        public bool Observe(long playerId, float squaredDistance)
        {
            bool inside = squaredDistance <= RadiusMeters * RadiusMeters;
            bool entered = wasInside.TryGetValue(playerId, out bool previous) && !previous && inside;
            wasInside[playerId] = inside;
            return entered;
        }

        public void Forget(long playerId)
        {
            wasInside.Remove(playerId);
        }
    }
}
