using UnityEngine;
using UnityEngine.EventSystems;
using MoreMountains.Tools;

public sealed class MobileTouchJoystickReset : MonoBehaviour, IPointerExitHandler
{
    private MMTouchJoystick joystick;
    private void Awake() { joystick = GetComponent<MMTouchJoystick>(); }
    public void OnPointerExit(PointerEventData eventData)
    {
        if (joystick != null) joystick.OnPointerUp(eventData);
    }
}
