using System.Collections.Generic;

public static class EntityRelations
{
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
