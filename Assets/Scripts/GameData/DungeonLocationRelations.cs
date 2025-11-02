using System.Collections.Generic;

/// <summary>
/// Dungeon Location kategorileri arasındaki doğal dost/düşman ilişkileri
/// EntityRelations.cs'den farklı olarak bu, dungeon kategorileri arasındaki ilişkileri tanımlar
/// </summary>
public static class DungeonLocationRelations
{
    /// <summary>
    /// Dungeon Location dostları
    /// Key: DungeonLocation enum değeri
    /// Value: Dost olduğu diğer DungeonLocation'ların listesi
    /// </summary>
    public static readonly Dictionary<DungeonLocation, List<DungeonLocation>> Friends = new Dictionary<DungeonLocation, List<DungeonLocation>>()
    {
        // InfernalBeings (0)
        { DungeonLocation.InfernalBeings, new List<DungeonLocation> {
            DungeonLocation.ShadowUndead,
            DungeonLocation.ChaosAncientBeasts
        }},
        
        // AquaEntities (1)
        { DungeonLocation.AquaEntities, new List<DungeonLocation> {
            DungeonLocation.NatureSpirits,
            DungeonLocation.CelestialBeings
        }},

        { DungeonLocation.AerialSpirits, new List<DungeonLocation> {
            DungeonLocation.CelestialBeings,
            DungeonLocation.NatureSpirits

        } },

        { DungeonLocation.ShadowUndead, new List<DungeonLocation> {
            DungeonLocation.InfernalBeings,
            DungeonLocation.ChaosAncientBeasts

        } },

        { DungeonLocation.NatureSpirits, new List<DungeonLocation> {
            DungeonLocation.AquaEntities,
            DungeonLocation.EarthbornTitans

        } },

         { DungeonLocation.CelestialBeings, new List<DungeonLocation> {
            DungeonLocation.AerialSpirits,
            DungeonLocation.AquaEntities

        } },

        { DungeonLocation.EarthbornTitans, new List<DungeonLocation> {
            DungeonLocation.NatureSpirits,
            DungeonLocation.InfernalBeings

            // ınfernal bazen dostmus o yüzden bir kontrol eklenmesi gerekiyor burada  şimdilik gerek yok
            

        } },

        { DungeonLocation.ChaosAncientBeasts, new List<DungeonLocation> {
            DungeonLocation.InfernalBeings,
            DungeonLocation.ShadowUndead



        } },
        
        
       
    };

   
    public static readonly Dictionary<DungeonLocation, List<DungeonLocation>> Enemies = new Dictionary<DungeonLocation, List<DungeonLocation>>()
    {
        // InfernalBeings (0)
        { DungeonLocation.InfernalBeings, new List<DungeonLocation> {
            DungeonLocation.CelestialBeings,
            DungeonLocation.AquaEntities,
            DungeonLocation.NatureSpirits
        }},
        
        // AquaEntities (1)
        { DungeonLocation.AquaEntities, new List<DungeonLocation> {
            DungeonLocation.InfernalBeings,
            DungeonLocation.EarthbornTitans
        }},

        { DungeonLocation.AerialSpirits, new List<DungeonLocation> {
            DungeonLocation.EarthbornTitans,
            DungeonLocation.ShadowUndead
        }},

        { DungeonLocation.ShadowUndead, new List<DungeonLocation> {
            DungeonLocation.AerialSpirits,
            DungeonLocation.CelestialBeings
        }},

        { DungeonLocation.NatureSpirits, new List<DungeonLocation> {
            DungeonLocation.InfernalBeings,
            DungeonLocation.ShadowUndead
        }},

         { DungeonLocation.CelestialBeings, new List<DungeonLocation> {
            DungeonLocation.InfernalBeings,
            DungeonLocation.ShadowUndead,
            DungeonLocation.ChaosAncientBeasts
        }},

        { DungeonLocation.EarthbornTitans, new List<DungeonLocation> {
            DungeonLocation.AquaEntities,
            DungeonLocation.AerialSpirits
        }},

        { DungeonLocation.ChaosAncientBeasts, new List<DungeonLocation> {
            DungeonLocation.NatureSpirits,
            DungeonLocation.CelestialBeings
        }},




    };
    
  
    public static bool AreFriends(DungeonLocation location1, DungeonLocation location2)
    {
        if (Friends.ContainsKey(location1) && Friends[location1].Contains(location2))
            return true;
        if (Friends.ContainsKey(location2) && Friends[location2].Contains(location1))
            return true;
        return false;
    }
    
    /// <summary>
    /// Belirli iki DungeonLocation arasında düşman ilişkisi var mı kontrol eder
    /// </summary>
    public static bool AreEnemies(DungeonLocation location1, DungeonLocation location2)
    {
        if (Enemies.ContainsKey(location1) && Enemies[location1].Contains(location2))
            return true;
        if (Enemies.ContainsKey(location2) && Enemies[location2].Contains(location1))
            return true;
        return false;
    }
}
