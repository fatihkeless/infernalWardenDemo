
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonHoverScript : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Glow Settings")]
    [SerializeField] private GameObject glowObject;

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
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (glowObject != null)
        {
            glowObject.SetActive(false);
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