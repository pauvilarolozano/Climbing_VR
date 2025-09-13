using UnityEngine;
using UnityEngine.UI;

public class EnduranceSliderBar : MonoBehaviour {

    [SerializeField] private HandGestureSystem hand;
    [SerializeField] private Transform handTransform;
    [SerializeField] private float latOffset;

    private Image staminaBar;

    float maxValue;
    float minValue;

    void Start() {

        maxValue = hand.getMaxEndurance();
        minValue = 0;

        staminaBar = GetComponent<Image>();
    }

    void Update() {
        float value = Mathf.Clamp(hand.getEnduranceValue(), minValue, maxValue);  
        staminaBar.fillAmount = value / maxValue;
        changeColor(value);

        this.transform.parent.position = handTransform.position -
            (handTransform.right * latOffset + handTransform.forward * 0.1f - handTransform.up * 0.1f); ;
    }

    private void changeColor(float endurance) {

         Color newColor;

        Color softRed = new Color(1f, 0.5f, 0.5f);    
        Color softYellow = new Color(1f, 1f, 0.5f);    
        Color softGreen = new Color(0.5f, 1f, 0.5f);   
        Color softBlack = new Color(3f, 0.3f, 0.3f);

        if (endurance > 66.6f) {
            newColor = Color.Lerp(softYellow, softGreen, (endurance - 50) / (100f - 50));
        } else if (endurance > 33.3f) {
            newColor = Color.Lerp(softRed, softYellow, (endurance - 20f) / (50f - 20));
        }else {
            newColor = Color.Lerp(softBlack,softRed, endurance / 20f);
        }
        
        staminaBar.color = newColor; 
    }
}
