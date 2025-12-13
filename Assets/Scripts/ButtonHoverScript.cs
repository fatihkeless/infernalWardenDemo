using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonHoverScript : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Glow Settings")]
    [SerializeField] private GameObject glowObject;
    
    [Header("Hover Sound")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private DungeonLocation dungeonLocation; // Eğer dungeon button'u ise

    private Button button;

    void Awake()
    {
        button = GetComponent<Button>();

        if (glowObject != null)
        {
            // Başlangıçta gizle
            glowObject.SetActive(false);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Button interactable değilse hover gösterme
        if (button != null && !button.interactable)
            return;

        if (glowObject != null)
        {
            glowObject.SetActive(true);
        }
        
        // Hover sesi çal
        PlayHoverSound();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (glowObject != null)
        {
            glowObject.SetActive(false);
        }
        
        // Hover sesini durdur
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopHoverSound();
        }
    }
    
    /// <summary>
    /// Hover sesi çal
    /// </summary>
    private void PlayHoverSound()
    {
        if (AudioManager.Instance == null)
        {
            return;
        }
        
        // Önce özel hover sound'a bak
        if (hoverSound != null)
        {
            // Özel hover sound için de hover source kullan (durdurulabilir olsun)
            AudioManager.Instance.PlayHoverSound(hoverSound);
            return;
        }
        
        // Eğer dungeon button'u ise, dungeon location'a göre ses çal
        // dungeonLocation default değeri 0 (ilk enum değeri) olabilir, bu yüzden kontrol ediyoruz
        if (System.Enum.IsDefined(typeof(DungeonLocation), dungeonLocation))
        {
            AudioManager.Instance.PlayDungeonHoverSound(dungeonLocation);
        }
    }

    // Manuel kontrol için
    public void ShowGlow()
    {
        if (glowObject != null)
            glowObject.SetActive(true);
    }

    public void HideGlow()
    {
        if (glowObject != null)
            glowObject.SetActive(false);
    }
}