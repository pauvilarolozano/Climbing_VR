using System.Collections.Generic;
using UnityEngine;

public class GenerateHoldDifficulty : MonoBehaviour {

    [SerializeField] private LayerMask layerMask;

    private GameObject[] foundHolds;
    private List<Pair<GameObject,float>> scores;

    private int grid;
    private float max;
    private float min;

    void Awake() {
        grid = 50;  
        max = float.NegativeInfinity;
        min = float.PositiveInfinity;

        scores = new List<Pair<GameObject, float>>();

        addCollidersAndDifficulty();

    }

    private void addCollidersAndDifficulty() {

        //GET ALL HOLDS
        foundHolds = GameObject.FindGameObjectsWithTag("HoldSlot");

        foreach (GameObject hold in foundHolds) {

            //ADD MESH TO HOLD

            Quaternion originalRotation = hold.transform.rotation;

            //ROTATE TO IDENTITY EVERY GO TO GENERATE THE SAME BOUNDING BOX
            hold.transform.rotation = Quaternion.identity;

            MeshCollider meshCol = hold.AddComponent<MeshCollider>(); 
            meshCol.convex = true;

            hold.layer = LayerMask.NameToLayer("HoldEvaluator");

            //CALCULATE SCORE ABOUT THE OBJECT VOLUME
            float score = calculateIndexDifficulty(hold);

            hold.transform.rotation = originalRotation;

            scores.Add(new Pair<GameObject, float>(hold,score));

            //GET MAX AND MIN TO NORMALIZE VOLUME IN A FUTURE
            if (score > max) max = score;
            if (score < min)  min = score;
        }

        Debug.Log(max);
        Debug.Log(min);
        
        //CALCULATE FINAL DIFFICULTY AND ASSIGN IT VALUE TO THE HOLD TAG
        foreach (Pair<GameObject,float> score in scores) {
            float normalized_volum = (score.second-min)/(max-min);

            float angle = Vector3.Angle(score.first.transform.up, Vector3.up);
            float angleFactor = Mathf.InverseLerp(0f, 180f, angle) * 2;

            float difficulty = (1-normalized_volum) + angleFactor;
            score.second = difficulty;

            DifficultyValue difficultyValue = score.first.AddComponent<DifficultyValue>();
            difficultyValue.difficulty = difficulty;
        }
    }
    

    private float calculateIndexDifficulty(GameObject hold) {

        Bounds boundingBox = hold.GetComponent<Renderer>().bounds;

        float height = boundingBox.size.y;
        float volumn = 0;

        Vector3 step = new Vector3(boundingBox.size.x / (grid - 1), 0, boundingBox.size.z / (grid - 1));

        for (int x = 0; x < grid; x++) {
            for (int z = 0; z < grid; z++) {
                
                Vector3 startPoint = new Vector3(boundingBox.min.x + step.x * x, boundingBox.min.y - 0.001f, boundingBox.min.z + step.z * z);

                if (Physics.Raycast(startPoint, Vector3.up, out RaycastHit hit, boundingBox.size.y * 2f, layerMask)) {
                    volumn += hit.distance;    
                }  
            }
        }

        float score = volumn * height;

        return score;
    }
}

[System.Serializable]
public class Pair<T1, T2> {
    public T1 first;
    public T2 second;

    public Pair(T1 first, T2 second) {
        this.first = first;
        this.second = second;
    }
}
