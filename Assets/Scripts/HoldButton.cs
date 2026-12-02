using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// HoldButton.cs — a UI button that reports held state (press-and-hold)
/// instead of click. Used for the ACCELERATE and BRAKE on-screen controls.
/// </summary>
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public Action<bool> OnChanged;
    bool _held;
    Image _image;
    Color _baseColor;

    void Awake()
    {
        _image = GetComponent<Image>();
        if (_image != null) _baseColor = _image.color;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        SetHeld(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        SetHeld(false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHeld(false); // releasing outside must not leave the button stuck
    }

    void SetHeld(bool held)
    {
        if (_held == held) return;
        _held = held;
        if (_image != null)
            _image.color = held ? _baseColor * 0.7f : _baseColor;
        if (OnChanged != null) OnChanged(held);
    }
}
