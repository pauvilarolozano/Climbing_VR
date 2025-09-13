using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;

public class PlayerLocomotion : MonoBehaviour {
    
    [SerializeField] private Transform headTransform;      
    [SerializeField] private Transform leftHandTransform;   
    [SerializeField] private Transform rightHandTransform;

    [SerializeField] private HandGestureSystem leftHand;
    [SerializeField] private HandGestureSystem rightHand;

    [SerializeField] private InputActionReference leftMoveAction;

    [SerializeField] private AudioClip footStepSound;
    [SerializeField] private AudioClip grabbedSound;
    [SerializeField] private AudioClip landingSound;

    private CharacterController characterController;
    private AudioSource audioSource;
    private enum LocomotionState { ON_GROUND, CLIMBING, FALLING }
    private enum MoveHandReference { LEFT, RIGHT, NONE }

    private LocomotionState locomotionState;
    private MoveHandReference moveHandRef;

    private Vector3 xroFixGrabbedPos;
    private Vector3 prevXroPos;

    private Vector3 lh_lastGrabbedPos;
    private Vector3 rh_lastGrabbedPos;

    private Vector3 falling_velocity;
    private float gravityOnGround;
    private float walkSpeed;

    private bool lh_isClimbing;
    private bool rh_isClimbing;

    private float stepInterval;
    private float stepCycle;

    private bool canLanding;

    private void Awake() {
        init_setup();
    }

    // Update is called once per frame
    void Update() {

        bool isLeftHandGrabbed = leftHand.getIsGrabbing();
        bool isRightHandGrabbed = rightHand.getIsGrabbing();

        //CHECK IF SOME HAND IS GRABBED
        if (isLeftHandGrabbed || isRightHandGrabbed) {

            if (locomotionState != LocomotionState.CLIMBING) {
                locomotionState = LocomotionState.CLIMBING;
            }

            handleClimbAction(isLeftHandGrabbed, isRightHandGrabbed);

            float enduranceMult = 1.0f;

            if (lh_isClimbing && rh_isClimbing) enduranceMult = 0.5f;

            leftHand.setEnduranceMultiplier(enduranceMult);
            rightHand.setEnduranceMultiplier(enduranceMult);

        } else {

            lh_isClimbing = false;
            rh_isClimbing = false;

            //PLAYER IS FALLING
            if (!characterController.isGrounded) {
                falling_velocity.y -= 0.1f;
                characterController.Move(falling_velocity*Time.deltaTime);
                locomotionState = LocomotionState.FALLING;

            //PLAYER IS ON THE GROUND
            } else {

                if (locomotionState == LocomotionState.FALLING && canLanding) {

                    audioSource.clip = landingSound;
                    audioSource.Play();

                    locomotionState = LocomotionState.ON_GROUND;
                    falling_velocity.y = 0f;

                    StartCoroutine(coroutineLanding());
                }

         
                Vector2 inputMovement = leftMoveAction.action.ReadValue<Vector2>();

                if (inputMovement != Vector2.zero) {
                    handleMoveAction(inputMovement);

                    stepCycle += Time.deltaTime;

                    if (stepCycle > stepInterval) {
                        audioSource.PlayOneShot(footStepSound);
                        stepCycle = 0f;
                    }

                } else stepCycle = 0f;
            }
        }
    }

    private void handleClimbAction(bool isLeftHandGrabbed, bool isRightHandGrabbed) {

        //GRABBED LEFT HAND IS DETECTED
        if (isLeftHandGrabbed) {

            //PLAYER STARTS TO CLIMB WITH LEFT HAND
            if (!lh_isClimbing) {

                lh_isClimbing = true;
                audioSource.clip = grabbedSound;
                audioSource.Play();

                lh_lastGrabbedPos = leftHand.getGrabbedWorldPosition();
                xroFixGrabbedPos = transform.position;
                prevXroPos = transform.position;

                moveHandRef = MoveHandReference.LEFT;

                //PLAYER IS CLIMBING WITH LEFT HAND AND WE GET A NEW OFFSET FROM LEFT
            } else if (lh_isClimbing && moveHandRef == MoveHandReference.LEFT) {
                Vector3 offset = leftHand.getClimbingOffset();
                Vector3 newPosition = xroFixGrabbedPos + offset;

                characterController.Move(newPosition - prevXroPos);
                prevXroPos = newPosition;
                leftHand.transform.position = lh_lastGrabbedPos;

                if (rh_isClimbing) rightHand.transform.position = rh_lastGrabbedPos;       
            }

            //LEFT HAND IS NOT GRABBED AND PLAYER IS NOT CLIMBING
        } else {
            lh_isClimbing = false;

            if (moveHandRef == MoveHandReference.LEFT && rh_isClimbing) {
                moveHandRef = MoveHandReference.RIGHT;
            }
        }

        //GRABBED RIGHT HAND IS DETECTED
        if (isRightHandGrabbed) {
            
            //PLAYER STARTS TO CLIMB WITH RIGHT HAND
            if (!rh_isClimbing) {
                rh_isClimbing = true;

                audioSource.clip = grabbedSound;
                audioSource.Play();

                rh_lastGrabbedPos = rightHand.getGrabbedWorldPosition();
                xroFixGrabbedPos = transform.position;
                prevXroPos = transform.position;

                moveHandRef = MoveHandReference.RIGHT;

                //PLAYER IS CLIMBING WITH RIGHT HAND AND WE GET A NEW OFFSET FROM RIGHT
            } else if (rh_isClimbing && moveHandRef == MoveHandReference.RIGHT) {
                Vector3 offset = rightHand.getClimbingOffset();
                Vector3 newPosition = xroFixGrabbedPos + offset;

                characterController.Move(newPosition - prevXroPos);
                prevXroPos = newPosition;
                rightHand.transform.position = rh_lastGrabbedPos;

                if (lh_isClimbing) leftHand.transform.position = lh_lastGrabbedPos;
            }

            //LEFT HAND IS NOT GRABBED AND PLAYER IS NOT CLIMBING
        } else {
            rh_isClimbing = false;

            if (moveHandRef == MoveHandReference.RIGHT && lh_isClimbing) 
                moveHandRef = MoveHandReference.LEFT;
        }
    }

    private void handleMoveAction(Vector2 input) {
        Vector3 forward = headTransform.forward;
        Vector3 right = headTransform.right;

        //CALCULATE INPUT DIRECTION
        Vector3 desiredMove = forward*input.y + right*input.x;
        desiredMove.y = gravityOnGround;

        //APPLY NEW MOVEMENT TO THE CHARACTER CONTROLLER
        characterController.Move(desiredMove * walkSpeed * Time.deltaTime);  
    }

    private IEnumerator coroutineLanding() {
        canLanding = false;
        yield return new WaitForSeconds(0.5f);
        canLanding = true;
    }

    private void init_setup() {
        characterController = GetComponent<CharacterController>();
        audioSource = GetComponent<AudioSource>();

        locomotionState = LocomotionState.ON_GROUND;
        moveHandRef = MoveHandReference.NONE;

        xroFixGrabbedPos = Vector3.zero;
        prevXroPos = Vector3.zero;

        lh_lastGrabbedPos = Vector3.zero;
        rh_lastGrabbedPos = Vector3.zero;

        falling_velocity = Vector3.zero;
        gravityOnGround = -0.1f;
        walkSpeed = 3.0f;

        lh_isClimbing = false;
        rh_isClimbing = false;

        stepInterval = 0.6f;
        stepCycle = 0f;

        canLanding = true;
    }
}
