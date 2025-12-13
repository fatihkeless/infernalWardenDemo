using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GameState
{
    public int currentDay = 1;
    public List<int> waitlistIDs = new List<int>(); // Waitlist entity ID listesi
    
    // ListGiven eventlerini takip etmek için
    public List<AcceptedListEvent> acceptedListEvents = new List<AcceptedListEvent>(); // Kabul edilmiş özel listeler
    
    public bool introVideoPlayed = false; // Intro video oynatıldı mı?
    
    public GameState()
    {
        currentDay = 1;
        waitlistIDs = new List<int>();
        acceptedListEvents = new List<AcceptedListEvent>();
        introVideoPlayed = false;
    }
}

/// <summary>
/// Kabul edilmiş ListGiven eventini ve takip bilgilerini tutar
/// </summary>
[System.Serializable]
public class AcceptedListEvent
{
    public int day; // Hangi günde kabul edildi
    public string eventResult; // Event'in result string'i (örn: "Kalen List Given")
    public List<EntityName> specialList = new List<EntityName>(); // 3 kişilik liste
    public List<bool> listCompleted = new List<bool>(); // Her kişi için tamamlandı mı? (index sırasına göre)
    public string listTargetEntity; // Liste hedefi
    public string specialEndingVideo; // 3. kişi iptal edilirse oynatılacak video/ending ismi
    public bool isCompleted = false; // Tüm liste tamamlandı mı?
    public string bookPageName; // BookScript'e eklenen sayfa GameObject'inin ismi (kayıt için)
    
    public AcceptedListEvent()
    {
        specialList = new List<EntityName>();
        listCompleted = new List<bool>();
    }
}

