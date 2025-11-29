using System.Collections.Generic;

public static class EntityRelations
{
    /// <summary>
    /// İki entity'nin arkadaş olup olmadığını kontrol et
    /// </summary>
    public static bool AreFriends(int entityID1, int entityID2)
    {
        if (Friends.ContainsKey(entityID1) && Friends[entityID1].Contains(entityID2))
        {
            return true;
        }
        
        if (Friends.ContainsKey(entityID2) && Friends[entityID2].Contains(entityID1))
        {
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// İki entity'nin düşman olup olmadığını kontrol et
    /// Gender NPC olanlar otomatik olarak Enemies listesindeki NPC'lerle düşman olur
    /// </summary>
    public static bool AreEnemies(int entityID1, int entityID2, EntityData entity1 = null, EntityData entity2 = null)
    {
        // Normal düşman kontrolü
        if (Enemies.ContainsKey(entityID1) && Enemies[entityID1].Contains(entityID2))
        {
            return true;
        }
        
        if (Enemies.ContainsKey(entityID2) && Enemies[entityID2].Contains(entityID1))
        {
            return true;
        }
        
        // NPC özel kontrol: Gender NPC olanlar, Enemies listesinde NPC olanlarla düşman
        if (entity1 != null && entity2 != null)
        {
            // Entity1 Gender NPC ise ve Entity2 Enemy listesinde NPC varsa
            if (entity1.Gender == Gender.Npc && entity1.Enemies != null)
            {
                foreach (EntityName enemyName in entity1.Enemies)
                {
                    // Eğer düşman listesinde NPC varsa ve entity2 de NPC ise
                    if (enemyName == EntityName.Npc && entity2.Gender == Gender.Npc)
                    {
                        return true;
                    }
                }
            }
            
            // Entity2 Gender NPC ise ve Entity1 Enemy listesinde NPC varsa
            if (entity2.Gender == Gender.Npc && entity2.Enemies != null)
            {
                foreach (EntityName enemyName in entity2.Enemies)
                {
                    // Eğer düşman listesinde NPC varsa ve entity1 de NPC ise
                    if (enemyName == EntityName.Npc && entity1.Gender == Gender.Npc)
                    {
                        return true;
                    }
                }
            }
        }
        
        return false;
    }
    
    public static readonly Dictionary<int, List<int>> Friends = new Dictionary<int, List<int>>()
    {
        { 0, new List<int>{ 9, 1, 3 } },
        { 1, new List<int>{ 2, 9, 18 } },
        { 2, new List<int>{ 1, 18 } },
        { 3, new List<int>{ 0, 2 } },
        { 4, new List<int>{ 12, 13, 17 } },
        { 5, new List<int>{ 4, 6 } },
        { 6, new List<int>{ 4, 12 } },
        { 7, new List<int>{ 8 } },
        { 8, new List<int>{ 15, 17 } },
        { 9, new List<int>{ 0, 1 } },
        { 10, new List<int>{ 2, 9 } },
        { 11, new List<int>{ 10, 2 } },
        { 12, new List<int>{ 13, 4 } },
        { 13, new List<int>{ 12, 4 } },
        { 14, new List<int>{ 13, 17 } },
        { 15, new List<int>{ 8, 17 } },
        { 16, new List<int>{ 17, 15 } },
        { 17, new List<int>{ 8, 16 } },
        { 18, new List<int>{ 2, 1 } },
        { 19, new List<int>{ 9, 20 } },
    };

    public static readonly Dictionary<int, List<int>> Enemies = new Dictionary<int, List<int>>()
    {
        { 0, new List<int>{ 4, 15, 5 } },
        { 1, new List<int>{ 16, 17, 13 } },
        { 2, new List<int>{ 15, 13, 12 } },
        { 3, new List<int>{ 8, 15 } },
        { 4, new List<int>{ 0, 9, 20 } },
        { 5, new List<int>{ 0, 19, 8 } },
        { 6, new List<int>{ 7, 9 } },
        { 7, new List<int>{ 6, 20 } },
        { 8, new List<int>{ 3, 1 } },
        { 9, new List<int>{ 4, 16 } },
        { 10, new List<int>{ 16, 17 } },
        { 11, new List<int>{ 13, 15 } },
        { 12, new List<int>{ 2, 0 } },
        { 13, new List<int>{ 2, 10 } },
        { 14, new List<int>{ 2, 18 } },
        { 15, new List<int>{ 1, 2, 0 } },
        { 16, new List<int>{ 1, 9, 10 } },
        { 17, new List<int>{ 2 } },
        { 18, new List<int>{ 15, 17 } },
        { 19, new List<int>{ 5, 13 } },
    };
}
