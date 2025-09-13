using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

public class HandGestureSystem : MonoBehaviour {

    [SerializeField] private InputActionReference handPositionInput;
    [SerializeField] private InputActionReference handRotationInput;
    [SerializeField] private InputActionReference grabActionInput;
    [SerializeField] private InputActionReference hapticActionInput;


    private Animator animator;

    private Quaternion newDeviceRotation;
    private Vector3 newDevicePosition;

    private Vector3 grabbedDevicePosition;
    private Vector3 grabbedWorldPosition;

    private Vector3 climbing_offset;

    private bool isGrabbing;
    private bool isInsideClimbTrigger;
    private bool bt_climbing_isPressed;

    private bool readyAgain;

    private float max_endurance;
    private float endurance;
    private float endurance_recover;
    private float endurance_decline;
    private float enduranceMult;
    private float holdDifficulty;


    public float minIntervalo;
    public float maxIntervalo;
    public float amplitude;
    public float pulseDuration;   

    private float smooth;

    private void Awake() {
        init_setup();
    }

    private void Update() {
        handleInputSystemTracking();
        handleOutsideClimbTrigger();

        if (isGrabbing) {
            endurance -= endurance_decline * enduranceMult * holdDifficulty * Time.deltaTime;

            if (endurance < 0) {
                endurance = 0;
                isGrabbing = false;   

                StartCoroutine(recoverCoroutine());
            }

        } else if (endurance < max_endurance && readyAgain){
            endurance += endurance_recover * Time.deltaTime;
        }        
    }

    private void init_setup() {

        animator = GetComponent<Animator>();

        newDeviceRotation = Quaternion.identity;
        newDevicePosition = Vector3.zero;

        grabbedDevicePosition = Vector3.zero;
        grabbedWorldPosition = Vector3.zero;
        climbing_offset = Vector3.zero;

        isGrabbing = false;
        isInsideClimbTrigger = false;
        bt_climbing_isPressed = false;

        readyAgain = true;

        max_endurance = 100;
        endurance = max_endurance;
        endurance_recover = 4;
        endurance_decline = 3.5f;
        enduranceMult = 1;

        holdDifficulty = 1;

        smooth = 0.3f;

        minIntervalo = 1.0f;
        maxIntervalo = 0.1f;
        amplitude = 0.5f;
        pulseDuration = 0.05f;
}

    private void handleInputSystemTracking() {
        bt_climbing_isPressed = grabActionInput.action.IsPressed();

        newDevicePosition = handPositionInput.action.ReadValue<Vector3>();
        newDeviceRotation = handRotationInput.action.ReadValue<Quaternion>();
    }

    private void handleOutsideClimbTrigger() {
        if (!isInsideClimbTrigger) {

            transform.localPosition = Vector3.Lerp(transform.localPosition, newDevicePosition, smooth); 
            transform.localRotation = Quaternion.Lerp(transform.localRotation, newDeviceRotation, smooth);

            if (bt_climbing_isPressed && readyAgain) 
                animator.SetBool("isGrabbing", true);
            else 
                animator.SetBool("isGrabbing", false);         
        }
    }

    private void OnTriggerStay(Collider other) {

        if (other.tag == "HoldSlot") {

            handleClimb(other);


        } 
    }

    private void OnTriggerExit(Collider other) {
        if (other.tag == "HoldSlot") {
            isInsideClimbTrigger = false;
            holdDifficulty = 1;
        }
    }

    private void handleClimb(Collider holdSlot) {

        isInsideClimbTrigger = true;

        if (bt_climbing_isPressed && endurance > 0) {

            //IF THE HAND WAS NOT GRABBING, NOW IT IS
            if (!isGrabbing && readyAgain) {

                holdDifficulty = holdSlot.gameObject.GetComponent<DifficultyValue>().difficulty;

                isGrabbing = true;

                StartCoroutine(vibrationCoroutine());

                grabbedWorldPosition = transform.position;
                grabbedDevicePosition = newDevicePosition;

                climbing_offset = newDevicePosition - grabbedDevicePosition;

                animator.SetBool("isGrabbing", true);

                //CALCULATING THE CLIMBING OFFSET
            } else {

                climbing_offset = newDevicePosition - grabbedDevicePosition;
                climbing_offset.x = -climbing_offset.x;
                climbing_offset.z = -climbing_offset.z;
            }

        } else {

            //NOW THE HAND HAS TO STOP GRABBING
            if (isGrabbing) {
                isGrabbing = false;
                climbing_offset = Vector3.zero;
                animator.SetBool("isGrabbing", false);

            //IF THE HAND DOES NOT TRY TO CLIMB AND IS NOT CLIMBING, WE MOVE IT
            } else {
                transform.localPosition = Vector3.Lerp(transform.localPosition, newDevicePosition, smooth);
                transform.localRotation = Quaternion.Lerp(transform.localRotation, newDeviceRotation, smooth);
            }

        }


    }

    private IEnumerator recoverCoroutine(){
        readyAgain = false;
        yield return new WaitForSeconds(1);
        readyAgain = true;
    }

    private IEnumerator vibrationCoroutine() {
        while (isGrabbing) {

            float normalizedEndurance = Mathf.InverseLerp(100, 0, endurance);
            float intervalo = Mathf.Lerp(minIntervalo, maxIntervalo, normalizedEndurance);

            Vibrate(amplitude, pulseDuration);

            yield return new WaitForSeconds(intervalo); 
        }
    }

    public void Vibrate(float amplitude, float duration) {
        var devices = hapticActionInput.action.controls;
        foreach (var device in devices) {
            if (device.device is XRControllerWithRumble xrController) {
                xrController.SendImpulse(amplitude, duration);
            }
        }
    }

    public Vector3 getGrabbedWorldPosition() {
        return grabbedWorldPosition;
    }

    public float getEnduranceValue() {
        return endurance;
    }

    public float getMaxEndurance() {
        return max_endurance;
    }

    public Vector3 getClimbingOffset() {
        return -climbing_offset;
    }

    public bool getIsGrabbing() {
        return isGrabbing;
    }

    public void setEnduranceMultiplier(float value) { 
        enduranceMult = value;
    }
}
