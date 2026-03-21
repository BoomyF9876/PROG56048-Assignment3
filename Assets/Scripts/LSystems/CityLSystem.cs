using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

public class CityLSystem : MonoBehaviour
{
    [Header("Road Prefab")]
    [SerializeField] private GameObject roadPrefab;
    [SerializeField] private int roadPrefabNativeLength = 1;
    private float roadLength = 1;

    [Header("House Prefabs")]
    [SerializeField] private List<GameObject> housePrefabs = new List<GameObject>();
    [SerializeField] private int houseOffset = 1;

    [SerializeField] private int stepSize = 2;
    private float currentStepSize = 2;
    [SerializeField] private float angle = 90.0f;

    [SerializeField] private List<Rule> rules = new();
    [SerializeField] private string axiom;
    [SerializeField] private string sentence;

    [SerializeField] private Vector3 turtlePosition;
    [SerializeField] private Vector3 turtleDirection;
    [SerializeField] private Vector3 lastRoadDirection;
    private Stack<TurtleState> stateStack = new();
    private LineRenderer lineRenderer;

    public enum ColorType
    {
        Random,
        Monochromatic,
        Fixed
    }
    [Tooltip("The color type is the type of color to use.")]
    [SerializeField] private ColorType colorType = ColorType.Fixed;
    [Tooltip("The fixed color is the color to use when the color type is fixed.")]
    [SerializeField] private Color fixedColor = Color.green;

    [Serializable]
    public struct Rule
    {
        [Tooltip("The variable is the character to replace.")]
        public char variable;
        [Tooltip("The production is the string to replace the variable with.")]
        public string production;

        public Rule(char variable, string production)
        {
            this.variable = variable;
            this.production = production;
        }
    }

    [Serializable]
    private struct TurtleState
    {
        public Vector3 position;
        public Vector3 direction;
        public Vector3 lastRoadDirection;

        public TurtleState(Vector3 pos, Vector3 dir, Vector3 lastDir)
        {
            position = pos;
            direction = dir;
            lastRoadDirection = lastDir;
        }
    }

    public void Start()
    {
        axiom = "F";
        rules.Add(new Rule('F', "FF[+FGGF][-FGGF]FF"));
        rules.Add(new Rule('F', "FF[+FG+FG-FG][-FG-FG+FG]FF"));
        Reset();
        Debug.Log(sentence);
    }

    public void Reset()
    {
        sentence = axiom;
        currentStepSize = stepSize;
        Draw();
    }

    /// <summary>
    /// Generates a new sentence based on the rules.
    /// </summary>
    public void Generate()
    {
        string newSentence = "";
        foreach (char c in sentence)
        {
            bool found = false;
            for (int i = 0; i < rules.Count; i++)
            {
                if (c == rules[i].variable)
                {
                    newSentence += rules[i].production;
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                newSentence += c;
            }
        }
        currentStepSize *= .5f;
        sentence = newSentence;
        Debug.Log(sentence);
        Draw();
    }

    /// <summary>
    /// Draws the fractal.
    /// </summary>
    public void Draw()
    {
        // Clear previous drawings first
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        turtlePosition = transform.position;
        turtleDirection = transform.forward;

        stateStack.Clear();

        // Start the first branch
        GameObject currentLineObj = CreateLineRendererObject();
        LineRenderer currentLR = currentLineObj.GetComponent<LineRenderer>();
        List<Vector3> currentPositions = new List<Vector3>();
        currentPositions.Add(turtlePosition); // starting point

        foreach (char c in sentence)
        {
            switch (c)
            {
                case 'F':
                    turtlePosition += turtleDirection * currentStepSize;
                    currentPositions.Add(turtlePosition);
                    break;

                case 'G':
                    SpawnHouse();
                    break;

                case '+':
                    turtleDirection = Quaternion.Euler(0, angle, 0) * turtleDirection;
                    break;

                case '-':
                    turtleDirection = Quaternion.Euler(0, -angle, 0) * turtleDirection;
                    break;

                case '[':
                    stateStack.Push(new TurtleState(turtlePosition, turtleDirection, lastRoadDirection));
                    break;

                case ']':
                    if (stateStack.Count > 0)
                    {
                        TurtleState saved = stateStack.Pop();
                        turtlePosition = saved.position;
                        turtleDirection = saved.direction;
                        lastRoadDirection = turtleDirection;
                    }

                    Vector3 centre = turtlePosition + turtleDirection * (roadLength * 0.5f);
                    GameObject road = Instantiate(roadPrefab, centre,
                        Quaternion.LookRotation(turtleDirection), transform);

                    // Scale proportionally (divide by native length so any prefab size works)
                    Vector3 s = road.transform.localScale;
                    road.transform.localScale = new Vector3(s.x, s.y,
                        s.z * (roadLength / roadPrefabNativeLength));

                    turtlePosition += turtleDirection * roadLength;
                    break;
            }
        }
    }

    /// <summary>
    /// Creates a new LineRenderer object.
    /// </summary>
    /// <returns>The LineRenderer object.</returns>
    private GameObject CreateLineRendererObject()
    {
        GameObject go = new GameObject("Branch");
        go.transform.SetParent(transform);  // <-- Important: parent immediately
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.material = new Material(Shader.Find("Unlit/Color"));

        switch (colorType)
        {
            case ColorType.Random:
                lr.material.color = new Color(
                    UnityEngine.Random.Range(0.0f, 1.0f),
                    UnityEngine.Random.Range(0.0f, 1.0f),
                    UnityEngine.Random.Range(0.0f, 1.0f)
                );
                break;

            case ColorType.Monochromatic:
                Color.RGBToHSV(fixedColor, out float h, out float s, out float v);
                float newS = Mathf.Clamp01(s + UnityEngine.Random.Range(-0.2f, 0.3f));
                float newV = Mathf.Clamp01(v + UnityEngine.Random.Range(-0.3f, 0.2f));
                lr.material.color = Color.HSVToRGB(h, newS, newV);
                break;

            case ColorType.Fixed:
                lr.material.color = fixedColor;
                break;
        }

        lr.startWidth = 0.1f;
        lr.endWidth = 0.1f;
        lr.useWorldSpace = true;
        lr.positionCount = 0; // will set later

        return go;
    }

    private void SpawnHouse()
    {
        if (housePrefabs == null || housePrefabs.Count == 0) return;
        GameObject prefab = housePrefabs[UnityEngine.Random.Range(0, housePrefabs.Count)];
        if (prefab == null) return;

        float side = UnityEngine.Random.value > 0.5f ? 1f : -1f;          // left or right
        Vector3 roadRight = Quaternion.Euler(0, 90f, 0) * lastRoadDirection;
        Vector3 spawnPos = turtlePosition + roadRight * (houseOffset * side);
        Vector3 faceDir = roadRight * -side;                                  // face the road

        Instantiate(prefab, spawnPos, Quaternion.LookRotation(faceDir), transform);
    }
}
