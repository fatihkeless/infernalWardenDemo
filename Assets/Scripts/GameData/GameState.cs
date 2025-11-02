using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GameState
{
    public int currentDay = 1;
    public List<int> dailyEntityIDs = new List<int>(); // Günlük entity ID listesi (Queue serialize edilemez)
    public List<int> waitlistIDs = new List<int>(); // Waitlist entity ID listesi
    
    public GameState()
    {
        currentDay = 1;
        dailyEntityIDs = new List<int>();
        waitlistIDs = new List<int>();
    }
}

