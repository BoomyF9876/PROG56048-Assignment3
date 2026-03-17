using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// L-Systems is a fractal-generating algorithm that uses a set of rules to generate a string of characters.
/// The string is then used to generate a fractal by drawing lines and curves.
/// </summary>
public class LSystems : MonoBehaviour
{
    [Header("L-Systems")]  
    [Tooltip("The axiom is the starting string.")]
    [SerializeField] private string axiom;
    [Tooltip("The sentence is the current string.")]
    [SerializeField] private string sentence;
    [Tooltip("The rules are the production rules.")]
    [SerializeField] private List<Rule> rules = new();
    [Tooltip("The step size is the distance between each step.")]
    [SerializeField] private float stepSize = 3f;
    private float currentStepSize = 3f;
    [Tooltip("The angle is the rotation angle between each step.")]
    [SerializeField] private float angle = 25f;
    [Tooltip("The position is the starting position.")]
    [SerializeField] private Vector3 position;
    [Tooltip("The direction is the starting direction.")]
    [SerializeField] private Vector3 direction;
    private Stack<State> stateStack = new();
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
    private struct State
    {
        public Vector3 position;
        public Vector3 direction;

        public State(Vector3 pos, Vector3 dir)
        {
            position = pos;
            direction = dir;
        }
    }

    public void Start() 
    {
        axiom = "F";
        rules.Add(new Rule('F', "FF+[+F-F-F]-[-F+F+F]"));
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
    /// Creates a new LineRenderer object.
    /// </summary>
    /// <returns>The LineRenderer object.</returns>
    private GameObject CreateLineRendererPrefab()
    {
        GameObject go = new GameObject("Line");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.material = new Material(Shader.Find("Unlit/Color"));
        lr.material.color = Color.green;
        lr.startWidth = 0.1f;
        lr.endWidth = 0.1f;
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        go.hideFlags = HideFlags.HideAndDontSave;
        return go;
    }

    /// <summary>
    /// Generates a new sentence based on the rules.
    /// </summary>
    public void Generate()
    {
        string newSentence = "";
        foreach(char c in sentence)
        {
            bool found = false;
            for(int i = 0; i < rules.Count; i++)
            {
                if(c == rules[i].variable)
                {
                    newSentence += rules[i].production;
                    found = true;
                    break;
                }
            }
            if(!found)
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
            Destroy(transform.GetChild(i).gameObject);
        }

        position = transform.position;
        direction = transform.up;

        stateStack.Clear();

        // Start the first branch
        GameObject currentLineObj = CreateLineRendererObject();
        LineRenderer currentLR = currentLineObj.GetComponent<LineRenderer>();
        List<Vector3> currentPositions = new List<Vector3>();
        currentPositions.Add(position); // starting point

        foreach (char c in sentence)
        {
            switch (c)
            {
                case 'F':
                    position += direction * currentStepSize;
                    currentPositions.Add(position);
                    break;

                case '+':
                    direction = Quaternion.Euler(0, 0, angle) * direction;
                    break;

                case '-':
                    direction = Quaternion.Euler(0, 0, -angle) * direction;
                    break;

                case '[':
                    stateStack.Push(new State(position, direction));
                    break;

                case ']':
                    if (stateStack.Count > 0)
                    {
                        State saved = stateStack.Pop();
                        position = saved.position;
                        direction = saved.direction;
                    }

                    // Finalize current branch
                    FinalizeCurrentBranch(currentLineObj, currentLR, currentPositions);

                    // Start new branch from restored position
                    currentLineObj = CreateLineRendererObject();
                    currentLR = currentLineObj.GetComponent<LineRenderer>();
                    currentPositions = new List<Vector3>();
                    currentPositions.Add(position); // continue from branch point
                    break;
            }
        }

        // Don't forget the last (main) branch!
        FinalizeCurrentBranch(currentLineObj, currentLR, currentPositions);
    }

    /// <summary>
    /// Creates a new LineRenderer object with random thickness.
    /// </summary>
    /// <returns>The LineRenderer object.</returns>
    private GameObject CreateLineRendererObjectWithThickness()
    {
        GameObject go = new GameObject("Branch");
        go.transform.SetParent(transform);

        LineRenderer lr = go.AddComponent<LineRenderer>();
        Material mat = new Material(Shader.Find("Unlit/Color"));

        // Random green shade
        mat.color = new Color(
            UnityEngine.Random.Range(0.1f, 0.4f),
            UnityEngine.Random.Range(0.7f, 1.0f),
            UnityEngine.Random.Range(0.1f, 0.3f)
        );

        // Random thickness, thinner for deeper branches if you want
        float thickness = UnityEngine.Random.Range(0.06f, 0.12f);
        lr.startWidth = thickness;
        lr.endWidth = thickness * UnityEngine.Random.Range(0.7f, 1.0f);

        lr.material = mat;
        lr.useWorldSpace = true;

        return go;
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

    /// <summary>
    /// Finalizes the current branch.
    /// </summary>
    /// <param name="lineObj">The LineRenderer object.</param>
    /// <param name="lr">The LineRenderer.</param>
    /// <param name="positions">The positions.</param>
    private void FinalizeCurrentBranch(GameObject lineObj, LineRenderer lr, List<Vector3> positions)
    {
        if (positions.Count >= 2) // need at least 2 points to draw a line
        {
            lr.positionCount = positions.Count;
            lr.SetPositions(positions.ToArray());
        }
        else
        {
            // If only one point (rare), just destroy it
            Destroy(lineObj);
        }
    }
}
