using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : Singleton<PlayerInput>
{
    private ClimbAction climbingScript;
    private PlayerStateMachine stateMachine;

    // input variable
    private PlayerInputActions inputActions = null;

    ////// publically readable variables for getting input ///////////
    /// NOTE: please use these
    // move and look vectors
    public Vector2 movementInput = Vector2.zero;
    public Vector2 lookInput = Vector2.zero;

    // these variables are true when the player is HOLDING sprint or crouch
    public bool sprintInput = false;
    public bool crouchInput = false;
    public bool jumpInput = false;
    
    public Action<InputAction.CallbackContext> OnJump = delegate { }; // jump event
    public Action<InputAction.CallbackContext> OnInteract = delegate { };
    public bool interactionHeld = false;
    public event Action<InputAction.CallbackContext> OnAction = delegate { };


    /// <summary>The runtime copy of the actions this player reads input from (not the project asset).</summary>
    public InputActionAsset RuntimeAsset => inputActions?.asset;

    public void LoadBindingOverrides(string overrides)
    {
        inputActions.LoadBindingOverridesFromJson(overrides);
    }

    ////////
    protected override void Awake()
    {
        base.Awake();
        Debug.Log("I, PlayerInput.cs, hereby declare myself AWAKE!!!");

        inputActions = new PlayerInputActions();
        // new PlayerInputActions() builds its own copy of the actions, separate from the asset the settings
        // menu rebinds, so the saved rebinds have to be copied onto it or they never take effect in game.
        string overrides = SIGGD.Save.SaveManager.Instance?.Get<SIGGD.Save.Modules.InputOverrideModule>()?.OverridesJson;
        if (!string.IsNullOrEmpty(overrides)) inputActions.LoadBindingOverridesFromJson(overrides);
        // inputActions.LoadBindingOverridesFromJson(inputActions.asset.SaveBindingOverridesAsJson());

        // InputOverrideSaveModule.ApplyOverrides(inputActions);

        climbingScript = gameObject.GetComponent<ClimbAction>();
        stateMachine = gameObject.GetComponent<PlayerStateMachine>();
    }

    ////// when enabled, activate inputs
    private void OnEnable()
    {
        Debug.Log("I, PlayerInput.cs, hereby declare myself ENABLED!!!");

        inputActions.Enable();

        inputActions.Player.Move.performed += InputOnMove;
        inputActions.Player.Move.canceled += InputOnMove; // stop moving when input is canceled
        inputActions.Player.Look.performed += InputOnLook;
        inputActions.Player.Look.canceled += InputOnLook; // stop looking when input is canceled

        inputActions.Player.Attack.performed += InputAttack;
        inputActions.Player.Interact.performed += InputInteract;
        inputActions.Player.Interact.canceled += InputInteract;

        inputActions.Player.Crouch.performed += InputCrouch;
        inputActions.Player.Crouch.canceled += InputCrouch;
        inputActions.Player.Jump.performed += InputJump;
        inputActions.Player.Jump.canceled += InputJump;
        inputActions.Player.Sprint.performed += InputSprint;
        inputActions.Player.Sprint.canceled += InputSprint;

        //inputActions.Player.Climb.performed += InputClimb;
        inputActions.Player.ClimbLeft.performed += InputClimbLeft;
        inputActions.Player.ClimbLeft.canceled += InputClimbLeft;
        inputActions.Player.ClimbRight.performed += InputClimbRight;
        inputActions.Player.ClimbRight.canceled += InputClimbRight;

        // can be "performed" or "canceled"
        // performed = pressed down. canceled = released input
    }

    ////// when disabled, deactivate inputs
    private void OnDisable()
    {
        inputActions.Disable();

        inputActions.Player.Move.performed -= InputOnMove;
        inputActions.Player.Move.canceled -= InputOnMove;
        inputActions.Player.Look.performed -= InputOnLook;
        inputActions.Player.Look.canceled -= InputOnLook;

        inputActions.Player.Attack.performed -= InputAttack;
        inputActions.Player.Interact.performed -= InputInteract;

        inputActions.Player.Crouch.performed -= InputCrouch;
        inputActions.Player.Crouch.canceled -= InputCrouch;
        inputActions.Player.Jump.performed -= InputJump;
        inputActions.Player.Sprint.performed -= InputSprint;
        inputActions.Player.Sprint.canceled -= InputSprint;

        inputActions.Player.ClimbLeft.performed -= InputClimbLeft;
        inputActions.Player.ClimbLeft.canceled -= InputClimbLeft;
        inputActions.Player.ClimbRight.performed -= InputClimbRight;
        inputActions.Player.ClimbRight.canceled -= InputClimbRight;
    }

    // Added
    public void DebugToggleInput(bool enabled)
    {
        if (enabled) OnDisable();
        else OnEnable();
    }

    ////////////// input methods. Performed When inputing stuff ////////////
    private void InputOnMove(InputAction.CallbackContext callbackValue) {
        if (callbackValue.performed)
        {
            movementInput = callbackValue.ReadValue<Vector2>();
        }
        else if (callbackValue.canceled)
        {
            movementInput = Vector2.zero; // stop moving when input is canceled
        }
    }

    private void InputOnLook(InputAction.CallbackContext callbackValue) {
        if (callbackValue.performed)
        {
            lookInput = callbackValue.ReadValue<Vector2>();
        }
        else if (callbackValue.canceled)
        {
            lookInput = Vector2.zero; // stop looking when input is canceled
        }
    }


    //// jump, crouch, sprint inputs
    private void InputJump(InputAction.CallbackContext callbackValue) {
        // call something to jump (here)
        jumpInput = callbackValue.performed == true;
        
        OnJump?.Invoke(callbackValue);
    }
    private void InputCrouch(InputAction.CallbackContext callbackValue) {
        if (callbackValue.performed) { // player is holding down crouch
            crouchInput = true;

            if (stateMachine.IsCrouched == false) { 
                if (stateMachine.CanCrouch() == true) {
                    // begin a player crouch
                    stateMachine.ToggleCrouch(true);
                }
            }
        } else if (callbackValue.canceled) { // player let go of crouch
            crouchInput = false;

            if (stateMachine.IsCrouched == true) { 
                // begin a player crouch
                bool didUnCrouch = stateMachine.ToggleCrouch(false);
                if (didUnCrouch == false) {
                    // oh god oh no we gotta do something the player doesn't wanna crouch anymore but
                    // whats this?
                    // they're still crouched!
                    // all hope is lost.
                }
            }
        }
    }
    private void InputSprint(InputAction.CallbackContext callbackValue) {
        if (callbackValue.performed) { // player is holding down sprint
            sprintInput = true;
        } else if (callbackValue.canceled) { // player let go of sprint
            sprintInput = false;
        }
    }


    //// interact, attack inputs
    private void InputInteract(InputAction.CallbackContext callbackValue) {
        Debug.Log("Interact input detected");
        if (callbackValue.performed) {
            interactionHeld = true;
        } else if (callbackValue.canceled) {
            interactionHeld = false;
        }
        
        OnInteract?.Invoke(callbackValue);
    }

    private void InputAttack(InputAction.CallbackContext callbackValue) {
        // if not climbing, or about to climb, invoke attack
        if (!climbingScript.IsFacingClimbingWall() && !stateMachine.IsClimbing) {
            OnAction?.Invoke(callbackValue);
        }
    }

    // climbing
    private void InputClimb(InputAction.CallbackContext callbackValue)
    {
        // this is deprecated and replaced by InputClimbLeft and InputClimbRight

        // climbingScript.EnterClimbMode(); --> this will no longer work.
    }

    private void InputClimbLeft(InputAction.CallbackContext callbackValue)
    {
        // call climbing script to
        climbingScript.InputHand(callbackValue.performed, ClimbAction.Hand.LeftHand);
    }

    private void InputClimbRight(InputAction.CallbackContext callbackValue)
    {
        // call something to attack (here)
        climbingScript.InputHand(callbackValue.performed, ClimbAction.Hand.RightHand);
    }
}
