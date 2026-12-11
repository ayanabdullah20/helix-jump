using System.Collections.Generic;
using UnityEngine;

public class HelixController : MonoBehaviour
{
    public float rotationSpeed = .1f; // Speed of rotation
    public Vector2 startpos;
    public bool isSwiping;

    public GameObject stackprefab;
    public float gapbetweenstacks = 2f;
    private GameObject ball;
    private float loweststackY;
    private List<GameObject> stacklist = new List<GameObject>();
        //camera related
    private Camera MainCamera;
    private Vector3 cameraTargetpos;
    private Vector3 cameraStartPos;
    private float cameramovestarttime;
    public float cameramoveDuration = .08f;
    private float currentCameraMoveDuration;
    private bool iscameraMoving;
    public Player player;
    private Rigidbody helixBody;

    [Header("Levels mode")]
    [Tooltip("Colour of the safe slices, one per level, repeating.")]
    public Color[] levelColors =
    {
        new Color(1f, 0.93f, 0f), new Color(0.25f, 0.8f, 1f), new Color(0.55f, 0.95f, 0.35f),
        new Color(1f, 0.55f, 0.85f), new Color(0.7f, 0.5f, 1f), new Color(1f, 0.65f, 0.2f),
    };
    public Color finishColor = new Color(1f, 1f, 1f);

    // Swipe distances are measured against this screen width, so rotation feels the same on every phone.
    const float ReferenceScreenWidth = 1080f;

    private int totalStacks;     // Levels mode: normal stacks before the finish platform
    private int nextStackIndex;  // index of the next stack to place at the bottom
    private int clearedStacks;
    private Material themedSafe, finishMaterial;

    public int ClearedStacks => clearedStacks;
    public int TotalStacks => totalStacks;
    bool IsLevels => GameSession.Mode == GameMode.Levels;

    void Start()
    {
        ball = GameObject.FindGameObjectWithTag("Player");
        // A kinematic Rigidbody lets physics move all slice colliders together as one body when the
        // helix rotates, instead of rebuilding ~80 static colliders every frame.
        helixBody = GetComponent<Rigidbody>();
        if (!helixBody) helixBody = gameObject.AddComponent<Rigidbody>();
        helixBody.isKinematic = true;
        helixBody.useGravity = false;

        var prefabStack = stackprefab.GetComponent<Stack>();
        if (IsLevels)
        {
            totalStacks = GameSession.StacksForLevel(GameSession.Level);
            // Material copies made once per scene; never change the shared asset (that edits the .mat file in the Editor).
            themedSafe = new Material(prefabStack.safeMaterial);
            themedSafe.color = levelColors[(GameSession.Level - 1) % levelColors.Length];
            finishMaterial = new Material(prefabStack.safeMaterial);
            finishMaterial.color = finishColor;
        }
        spawninitialstacks();
        MainCamera = Camera.main;
        currentCameraMoveDuration = cameramoveDuration;
    }

    void OnDestroy()
    {
        if (themedSafe) Destroy(themedSafe);
        if (finishMaterial) Destroy(finishMaterial);
    }

    int CurrentDifficulty => IsLevels
        ? GameSession.DifficultyForLevel(GameSession.Level)
        : GameSession.DifficultyForScore(GameManager.instance ? GameManager.instance.score : 0);

    // Builds stack number `index` (0 = top). Returns false when the level has no more stacks to place.
    bool SetupStack(GameObject stack, int index)
    {
        var s = stack.GetComponent<Stack>();
        if (IsLevels)
        {
            if (index > totalStacks) return false;
            if (themedSafe) s.safeMaterial = themedSafe;
            if (index == totalStacks) { s.SetupFinish(finishMaterial); return true; }
        }
        s.generateRandomStack(index == 0, CurrentDifficulty);
        return true;
    }

    void spawninitialstacks()
    {
        for (int i = 0; i < 10; i++)
        {
            Vector3 spawnPos = new Vector3(0f, -i * gapbetweenstacks, 0f);
            GameObject stack = Instantiate(stackprefab, spawnPos, Quaternion.identity);
            if (!SetupStack(stack, i))
            {
                Destroy(stack);
                break;
            }
            stacklist.Add(stack);
            stack.transform.SetParent(transform);
            loweststackY = spawnPos.y;
            nextStackIndex = i + 1;
        }
    }
    private void Update()
    {
        if(player.isGameOver) return;
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                startpos = touch.position;
                isSwiping = true;
            }
            else if (touch.phase == TouchPhase.Moved && isSwiping)
            {
                RotateHelix(touch.position.x - startpos.x);
                startpos = touch.position;
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                isSwiping = false;
            }
        }
        else if (Input.GetMouseButtonDown(0))
        {
            startpos = Input.mousePosition;
            isSwiping = true;
        }
        else if (Input.GetMouseButton(0) && isSwiping)
        {
            RotateHelix(Input.mousePosition.x - startpos.x);
            startpos = Input.mousePosition;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            isSwiping = false;
        }
        checkstackclear();
        if(iscameraMoving && MainCamera)
        {
            float t = (Time.time - cameramovestarttime) / currentCameraMoveDuration;
            if(t < 1f)
            {
                t = Mathf.Clamp01(t);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                MainCamera.transform.position = Vector3.Lerp(cameraStartPos, cameraTargetpos, eased);
            }
            else
            {
                MainCamera.transform.position = cameraTargetpos;
                iscameraMoving = false;
                currentCameraMoveDuration = cameramoveDuration;
            }
        }
    }
    void checkstackclear()
    {
        if (!ball)
            return;
        for(int i = stacklist.Count - 1; i >= 0; i--)
        {
            if(stacklist[i] && ball.transform.position.y < stacklist[i].transform.position.y)
            {
                stackcleared(i);
                break;
            }
        }

    }

    // Called by the ball when it smashes through a stack during a combo.
    public void SmashStack(Stack stack)
    {
        int index = stacklist.IndexOf(stack.gameObject);
        if (index >= 0) stackcleared(index);
    }

    void stackcleared(int index)
    {
        GameObject clearedstack = stacklist[index];
        stacklist.RemoveAt(index);
        clearedStacks++;
        if (GameFeel.Instance) GameFeel.Instance.BreakStack(clearedstack.GetComponent<Stack>());
        if (player) player.OnStackPassed();

        // Reuse the cleared stack at the bottom instead of Destroy + Instantiate,
        // which caused garbage collection spikes on phones.
        if (SetupStack(clearedstack, nextStackIndex))
        {
            loweststackY -= gapbetweenstacks;
            clearedstack.transform.SetPositionAndRotation(new Vector3(0f, loweststackY, 0f), Quaternion.identity);
            stacklist.Add(clearedstack);
            nextStackIndex++;
        }
        else
        {
            clearedstack.SetActive(false); // Levels mode: everything down to the finish is already placed.
        }

        GameManager.instance.OnStackCleared(player ? player.ComboMultiplier : 1);

        if (MainCamera)
        {
            // If camera already had a pending target, accumulate downwards to avoid drift
            if (iscameraMoving)
            {
                cameraTargetpos += Vector3.down * gapbetweenstacks;
                currentCameraMoveDuration = Mathf.Max(0.03f, cameramoveDuration * 0.35f);
            }
            else
            {
                cameraStartPos = MainCamera.transform.position;
                cameraTargetpos = cameraStartPos + Vector3.down * gapbetweenstacks;
                currentCameraMoveDuration = cameramoveDuration;
            }
            // Always restart interpolation from current camera position
            cameraStartPos = MainCamera.transform.position;
            cameramovestarttime = Time.time;
            iscameraMoving = true;
        }
    }
    void RotateHelix(float swipedistance)
    {
        float normalized = swipedistance / Mathf.Max(1, Screen.width) * ReferenceScreenWidth;
        float rotationAmount = -normalized * rotationSpeed;
        transform.Rotate(0f, rotationAmount, 0f);
    }
}
