using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GameState
{
    public int currentDay = 1;
    public List<int> waitlistIDs = new List<int>(); // Waitlist entity ID listesi
    
    public GameState()
    {
        currentDay = 1;
        waitlistIDs = new List<int>();
    }
}

