using Microsoft.Xna.Framework;
using StardewValley;

namespace DontComitCrimes.Framework;

/// <summary>Finds NPCs that can see the player commit a crime. Pure geometry, no game mutation.</summary>
internal static class WitnessService
{
    public static Vector2 FacingVector(int facingDirection)
    {
        return facingDirection switch
        {
            0 => new Vector2(0, -1),
            1 => new Vector2(1, 0),
            2 => new Vector2(0, 1),
            3 => new Vector2(-1, 0),
            _ => Vector2.Zero
        };
    }

    /// <summary>Whether an awake NPC can see a point at <paramref name="targetTile"/>.</summary>
    public static bool CanSee(NPC npc, Vector2 targetTile, int radius, bool useFacingCone = true)
    {
        if (npc is null || npc.currentLocation is null || npc.isSleeping.Value || npc.IsInvisible)
            return false;

        Vector2 offset = targetTile - npc.Tile;
        float distance = offset.Length();
        if (distance > radius)
            return false;

        // Standing right next to someone is enough; no need to check their facing.
        if (!useFacingCone || distance <= 2.5f)
            return true;

        Vector2 direction = FacingVector(npc.FacingDirection);
        if (direction == Vector2.Zero)
            return true;

        return Vector2.Dot(Vector2.Normalize(offset), Vector2.Normalize(direction)) > 0.1f;
    }

    public static List<NPC> FindWitnesses(Farmer player, int radius, NPC? ignore = null, int bonusRadius = 0)
    {
        List<NPC> witnesses = new();
        GameLocation? location = player.currentLocation;
        if (location is null)
            return witnesses;

        foreach (NPC npc in location.characters)
        {
            if (ReferenceEquals(npc, ignore) || npc is null || !npc.IsVillager)
                continue;

            // Monsters and event actors are not town gossips.
            if (string.IsNullOrWhiteSpace(npc.Name) || npc.Name.StartsWith("DCC_", StringComparison.Ordinal))
                continue;

            if (CanSee(npc, player.Tile, radius + bonusRadius))
                witnesses.Add(npc);
        }

        return witnesses;
    }

    /// <summary>Find the closest awake adult villager the player can pickpocket.</summary>
    public static NPC? FindPickpocketTarget(Farmer player, float maxDistance = 2.4f)
    {
        GameLocation? location = player.currentLocation;
        if (location is null)
            return null;

        NPC? best = null;
        float bestDistance = maxDistance;
        foreach (NPC npc in location.characters)
        {
            if (npc is null || !npc.IsVillager || npc.isSleeping.Value || npc.IsInvisible)
                continue;
            if (string.IsNullOrWhiteSpace(npc.Name) || npc.Name.StartsWith("DCC_", StringComparison.Ordinal))
                continue;
            if (npc.Age <= 0)
                continue;
            if (npc.Name.Equals("Lewis", StringComparison.OrdinalIgnoreCase) && Game1.player.currentLocation is null)
                continue;

            float distance = Vector2.Distance(player.Tile, npc.Tile);
            if (distance < bestDistance || (best is not null && Math.Abs(distance - bestDistance) < 0.01f && npc.Tile.X < best.Tile.X))
            {
                best = npc;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>True when the NPC is in the same location, awake, and roughly looking at the player.</summary>
    public static bool IsWatching(NPC npc, Farmer player, int radius)
    {
        return npc.currentLocation == player.currentLocation && CanSee(npc, player.Tile, radius);
    }
}
