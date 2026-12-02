using UnityEngine;
using MoreMountains.Tools;
using HutongGames.PlayMaker;

/// Bridges Nice Touch controls into the existing Player PlayMaker FSMs.
/// It does not implement movement or jump physics.
public sealed class MobileTouchInputBridge : MonoBehaviour
{
    [SerializeField] private MMTouchJoystick moveJoystick;
    [SerializeField] private MMTouchButton jumpButton;
    [SerializeField] private Transform joystickKnob;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string movementFsmName = "Movement";
    [SerializeField] private string horizontalVariableName = "v_horizontalSpeed";
    [SerializeField] private string flipFsmName = "Flip";
    [SerializeField] private string flipLeftEventName = "\u5411\u5DE6";
    [SerializeField] private string flipRightEventName = "\u5411\u53F3";
    [SerializeField] private string jumpFsmName = "Jump";
    [SerializeField] private string jumpEventName = "\u6309\u4E0BK";
    [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.15f;

    private PlayMakerFSM movementFsm;
    private PlayMakerFSM flipFsm;
    private PlayMakerFSM jumpFsm;
    private FsmFloat horizontalVariable;
    private FsmFloat speedMultiplierVariable;
    private float touchHorizontal;
    private bool touchActive;
    private int lastTouchFacingDirection;
    private bool wired;

    private void Awake()
    {
        if (moveJoystick == null) moveJoystick = GetComponentInChildren<MMTouchJoystick>(true);
        if (jumpButton == null) jumpButton = GetComponentInChildren<MMTouchButton>(true);
        if (joystickKnob != null && moveJoystick != null)
        {
            moveJoystick.SetKnobTransform(joystickKnob);
            moveJoystick.SetNeutralPosition(joystickKnob.position);
        }
    }

    private void Start()
    {
        if (joystickKnob != null && moveJoystick != null)
        {
            moveJoystick.SetKnobTransform(joystickKnob);
            moveJoystick.SetNeutralPosition(joystickKnob.position);
        }
        ResolvePlayerFsms();
        if (moveJoystick != null)
        {
            moveJoystick.JoystickValue.AddListener(OnJoystickValue);
            moveJoystick.OnPointerUpEvent.AddListener(OnJoystickReleased);
        }
        if (jumpButton != null) jumpButton.ButtonPressedFirstTime.AddListener(OnJumpPressed);
        wired = true;
    }

    private void ResolvePlayerFsms()
    {
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player == null) return;
        foreach (PlayMakerFSM fsm in player.GetComponents<PlayMakerFSM>())
        {
            if (fsm.FsmName == movementFsmName) movementFsm = fsm;
            if (fsm.FsmName == flipFsmName) flipFsm = fsm;
            if (fsm.FsmName == jumpFsmName) jumpFsm = fsm;
        }
        if (movementFsm != null)
        {
            horizontalVariable = movementFsm.FsmVariables.GetFsmFloat(horizontalVariableName);
            speedMultiplierVariable = movementFsm.FsmVariables.GetFsmFloat("v_speedMul");
        }
    }

    private void Update()
    {
        if (movementFsm == null || jumpFsm == null || horizontalVariable == null) ResolvePlayerFsms();
    }

    private void LateUpdate()
    {
        if (horizontalVariable == null || !touchActive) return;

        // GetAxis in the original Movement FSM multiplies its input by v_speedMul.
        // Apply that same multiplier to touch input and leave keyboard input fully
        // under the original FSM so both input sources keep the same movement speed.
        float multiplier = speedMultiplierVariable != null ? speedMultiplierVariable.Value : 1f;
        float maximum = Mathf.Abs(multiplier);
        horizontalVariable.Value = Mathf.Clamp(touchHorizontal * multiplier, -maximum, maximum);
    }

    public void OnJoystickValue(Vector2 value)
    {
        touchHorizontal = Mathf.Abs(value.x) >= deadZone ? Mathf.Clamp(value.x, -1f, 1f) : 0f;
        touchActive = Mathf.Abs(touchHorizontal) > 0f;

        int facingDirection = touchActive ? (touchHorizontal < 0f ? -1 : 1) : 0;
        if (facingDirection == 0)
        {
            lastTouchFacingDirection = 0;
            return;
        }

        if (facingDirection == lastTouchFacingDirection) return;
        lastTouchFacingDirection = facingDirection;

        if (flipFsm == null) ResolvePlayerFsms();
        if (flipFsm == null) return;

        // Reuse the existing Flip FSM transitions; its SetScale actions still own facing.
        flipFsm.SendEvent(facingDirection < 0 ? flipLeftEventName : flipRightEventName);
    }

    public void OnJoystickReleased()
    {
        touchHorizontal = 0f;
        touchActive = false;
        lastTouchFacingDirection = 0;
        if (moveJoystick != null) moveJoystick.ResetJoystick();
    }

    public void OnJumpPressed()
    {
        if (jumpFsm == null) ResolvePlayerFsms();
        if (jumpFsm != null) jumpFsm.SendEvent(jumpEventName);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) ResetTouchState();
    }

    private void OnDisable()
    {
        ResetTouchState();
        if (!wired) return;
        if (moveJoystick != null)
        {
            moveJoystick.JoystickValue.RemoveListener(OnJoystickValue);
            moveJoystick.OnPointerUpEvent.RemoveListener(OnJoystickReleased);
        }
        if (jumpButton != null) jumpButton.ButtonPressedFirstTime.RemoveListener(OnJumpPressed);
        wired = false;
    }

    private void ResetTouchState()
    {
        touchHorizontal = 0f;
        touchActive = false;
        lastTouchFacingDirection = 0;
        if (moveJoystick != null) moveJoystick.ResetJoystick();
    }
}




