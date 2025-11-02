using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EntityTester : MonoBehaviour
{
    [SerializeField] private Entity entityData; // Inspector'dan ScriptableObject atanacak

    [SerializeField] private GameObject EntityImage; // Test etmek istediğimiz varlık ismi

    void Start()
    {
        if (entityData == null || entityData.entityDataList.Count == 0)
        {
            Debug.LogError("Entity ScriptableObject atanmadı veya liste boş!");
            return;
        }

        // 🎲 Listeden rastgele bir varlık seçelim
        int randomIndex = Random.Range(0, entityData.entityDataList.Count);
        EntityData selectedEntity = entityData.entityDataList[randomIndex];

       EntityImage.GetComponent<SpriteRenderer>().sprite = selectedEntity.Image;

        int id = selectedEntity.ID; // Enum karşılığı varsa EntityName'e çevirebiliriz

        Debug.Log($"🧿 Rastgele seçilen varlık: {(EntityName)id} ({selectedEntity.Name})");

        // Dost ve düşman listelerini al
        if (!EntityRelations.Friends.ContainsKey(id) || !EntityRelations.Enemies.ContainsKey(id))
        {
            Debug.LogWarning($"{(EntityName)id} için dost/düşman verisi bulunamadı!");
            return;
        }

        List<int> friends = EntityRelations.Friends[id];
        List<int> enemies = EntityRelations.Enemies[id];



        // Dostları yazdır
        foreach (var friendId in friends)
            Debug.Log($"🤝 Dost: {(EntityName)friendId}");

        // Düşmanları yazdır
        foreach (var enemyId in enemies)
            Debug.Log($"⚔️ Düşman: {(EntityName)enemyId}");
    }
}
