using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

public class VrInteractionManager : MonoBehaviour
{
    private sealed class Grid
    {
        public Bounds bounds;
        public Renderer[] cells = new Renderer[100];
        public TMP_Text title;
    }

    private sealed class Controller
    {
        public XRNode node;
        public Transform anchor;
        public LineRenderer line;
        public bool triggerHeld;
        public bool rotateHeld;
    }

    private GameManager gameManager;
    private Grid playerGrid;
    private Grid enemyGrid;
    private Controller[] controllers;
    private TMP_Text statusText;
    private Transform statusPanel;
    private GameObject rotateButton;
    private GameObject restartButton;
    private BoxCollider rotateCollider;
    private BoxCollider restartCollider;
    private readonly GameObject[] gradeButtons = new GameObject[13];
    private readonly BoxCollider[] gradeColliders = new BoxCollider[13];
    private readonly GameObject[] answerButtons = new GameObject[4];
    private readonly BoxCollider[] answerColliders = new BoxCollider[4];
    private readonly TMP_Text[] answerLabels = new TMP_Text[4];
    private Material waterMaterial;
    private Material enemyWaterMaterial;
    private Material shipMaterial;
    private Material hitMaterial;
    private Material missMaterial;
    private Material previewMaterial;
    private Material invalidMaterial;
    private Material panelMaterial;
    private Material rayMaterial;
    private readonly List<Material> materials = new List<Material>();
    private readonly List<GameObject> hiddenModelShips = new List<GameObject>();
    private bool horizontal = true;
    private int hoveredPlayerPosition;
    private bool initialized;

    public bool Initialize(GameManager manager, GameObject model, Transform leftController, Transform rightController,
        Material materialTemplate)
    {
        if (manager == null || manager.gameBoard == null || manager.OpponentBoard == null ||
            model == null || leftController == null || rightController == null || materialTemplate == null)
        {
            Debug.LogError("Battleship VR requires both boards, the model, and both controller anchors.", this);
            return false;
        }

        Transform first = model.transform.Find("base_001");
        Transform second = model.transform.Find("base_002");
        Renderer firstRenderer = first != null ? first.GetComponent<Renderer>() : null;
        Renderer secondRenderer = second != null ? second.GetComponent<Renderer>() : null;
        if (firstRenderer == null || secondRenderer == null)
        {
            Debug.LogError("Battleship VR could not find both board surfaces.", this);
            return false;
        }

        Bounds firstBounds = firstRenderer.bounds;
        Bounds secondBounds = secondRenderer.bounds;
        if (firstBounds.size.x <= 0f || firstBounds.size.z <= 0f ||
            secondBounds.size.x <= 0f || secondBounds.size.z <= 0f)
        {
            Debug.LogError("Battleship VR board surfaces have invalid dimensions.", this);
            return false;
        }

        Camera viewer = Camera.main;
        if (viewer == null)
        {
            Debug.LogError("Battleship VR requires a main camera.", this);
            return false;
        }

        gameManager = manager;
        CreateMaterials(materialTemplate);

        bool firstIsPlayer = (firstBounds.center - viewer.transform.position).sqrMagnitude <=
                             (secondBounds.center - viewer.transform.position).sqrMagnitude;
        playerGrid = CreateGrid(firstIsPlayer ? firstBounds : secondBounds, "YOUR FLEET");
        enemyGrid = CreateGrid(firstIsPlayer ? secondBounds : firstBounds, "ENEMY");
        CreateStatusPanel(playerGrid.bounds, enemyGrid.bounds);
        controllers = new[]
        {
            CreateController(XRNode.LeftHand, leftController),
            CreateController(XRNode.RightHand, rightController)
        };
        foreach (Transform part in model.transform)
        {
            if (IsModelGamePiece(part.name) && part.gameObject.activeSelf)
            {
                hiddenModelShips.Add(part.gameObject);
                part.gameObject.SetActive(false);
            }
        }
        gameManager.Changed += Refresh;
        initialized = true;
        Refresh();
        return true;
    }

    private static bool IsModelGamePiece(string name)
    {
        foreach (string prefix in new[]
        {
            "ships_", "carrier_", "battleship_", "crusier_", "submarine_",
            "destroyer_", "hit_", "miss_", "killzone_"
        })
        {
            if (name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private void CreateMaterials(Material template)
    {
        waterMaterial = CreateMaterial(template, new Color(0.03f, 0.20f, 0.38f));
        enemyWaterMaterial = CreateMaterial(template, new Color(0.24f, 0.10f, 0.30f));
        shipMaterial = CreateMaterial(template, new Color(0.65f, 0.72f, 0.78f));
        hitMaterial = CreateMaterial(template, new Color(0.95f, 0.08f, 0.04f));
        missMaterial = CreateMaterial(template, Color.white);
        previewMaterial = CreateMaterial(template, new Color(0.05f, 0.85f, 0.35f));
        invalidMaterial = CreateMaterial(template, new Color(1f, 0.45f, 0.02f));
        panelMaterial = CreateMaterial(template, new Color(0.025f, 0.035f, 0.06f));
        rayMaterial = CreateMaterial(template, Color.yellow);
    }

    private Material CreateMaterial(Material template, Color color)
    {
        Material material = new Material(template);
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);
        else
            material.color = color;
        materials.Add(material);
        return material;
    }

    private Grid CreateGrid(Bounds bounds, string title)
    {
        Grid grid = new Grid { bounds = bounds };
        float width = bounds.size.x / 10f;
        float depth = bounds.size.z / 10f;
        float surfaceY = bounds.max.y + 0.012f;

        for (int row = 0; row < 10; row++)
        {
            for (int column = 0; column < 10; column++)
            {
                GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = title + " " + (char)('A' + row) + (column + 1);
                tile.transform.SetParent(transform, false);
                tile.transform.position = new Vector3(bounds.min.x + (column + 0.5f) * width,
                    surfaceY, bounds.min.z + (row + 0.5f) * depth);
                tile.transform.localScale = new Vector3(width * 0.93f, 0.004f, depth * 0.93f);
                Destroy(tile.GetComponent<Collider>());
                grid.cells[row * 10 + column] = tile.GetComponent<Renderer>();
            }
        }

        for (int index = 0; index < 10; index++)
        {
            CreateGridLabel(((char)('A' + index)).ToString(),
                new Vector3(bounds.min.x - width * 0.45f, surfaceY + 0.004f,
                    bounds.min.z + (index + 0.5f) * depth), width, depth);
            CreateGridLabel((index + 1).ToString(),
                new Vector3(bounds.min.x + (index + 0.5f) * width, surfaceY + 0.004f,
                    bounds.min.z - depth * 0.45f), width, depth);
        }

        GameObject titleObject = new GameObject(title + " Label");
        titleObject.transform.SetParent(transform, false);
        titleObject.transform.position = new Vector3(bounds.center.x, surfaceY + 0.10f, bounds.center.z);
        grid.title = titleObject.AddComponent<TextMeshPro>();
        grid.title.text = title;
        grid.title.fontSize = 0.18f;
        grid.title.alignment = TextAlignmentOptions.Center;
        grid.title.color = Color.yellow;
        grid.title.rectTransform.sizeDelta = new Vector2(bounds.size.x, 0.07f);
        return grid;
    }

    private void CreateGridLabel(string text, Vector3 position, float width, float depth)
    {
        GameObject labelObject = new GameObject("Coordinate " + text);
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.position = position;
        labelObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        label.text = text;
        label.fontSize = 0.09f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(width, depth);
    }

    private void CreateStatusPanel(Bounds player, Bounds enemy)
    {
        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "Battleship Instructions";
        panel.transform.SetParent(transform, false);
        panel.transform.position = new Vector3((player.center.x + enemy.center.x) * 0.5f,
            Mathf.Max(player.max.y, enemy.max.y) + 0.35f, (player.center.z + enemy.center.z) * 0.5f);
        panel.transform.localScale = new Vector3(1.05f, 0.24f, 0.01f);
        panel.GetComponent<Renderer>().sharedMaterial = panelMaterial;
        Destroy(panel.GetComponent<Collider>());
        statusPanel = panel.transform;

        GameObject textObject = new GameObject("Instructions Text");
        textObject.transform.SetParent(transform, false);
        statusText = textObject.AddComponent<TextMeshPro>();
        statusText.fontSize = 0.16f;
        statusText.color = Color.white;
        statusText.alignment = TextAlignmentOptions.Center;
        statusText.rectTransform.sizeDelta = new Vector2(1f, 0.18f);

        rotateButton = CreateButton("ROTATE", out rotateCollider);
        restartButton = CreateButton("RESTART", out restartCollider);
        for (int grade = 0; grade < gradeButtons.Length; grade++)
            gradeButtons[grade] = CreateButton(grade == 0 ? "K" : grade.ToString(), out gradeColliders[grade], 0.12f);
        for (int index = 0; index < answerButtons.Length; index++)
        {
            answerButtons[index] = CreateButton("", out answerColliders[index]);
            answerLabels[index] = answerButtons[index].GetComponentInChildren<TMP_Text>();
        }
    }

    private GameObject CreateButton(string label, out BoxCollider collider, float width = 0.22f)
    {
        GameObject button = GameObject.CreatePrimitive(PrimitiveType.Cube);
        button.name = label;
        button.transform.SetParent(transform, false);
        button.transform.localScale = new Vector3(width, 0.06f, 0.015f);
        button.GetComponent<Renderer>().sharedMaterial = shipMaterial;
        collider = button.GetComponent<BoxCollider>();
        collider.isTrigger = true;

        GameObject textObject = new GameObject(label + " Text");
        textObject.transform.SetParent(transform, false);
        TextMeshPro text = textObject.AddComponent<TextMeshPro>();
        text.text = label;
        text.fontSize = 0.13f;
        text.color = Color.black;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(width - 0.01f, 0.06f);
        textObject.transform.SetParent(button.transform, true);
        return button;
    }

    private Controller CreateController(XRNode node, Transform anchor)
    {
        GameObject rayObject = new GameObject(node + " Battleship Ray");
        rayObject.transform.SetParent(transform, false);
        LineRenderer line = rayObject.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.startWidth = 0.002f;
        line.endWidth = 0.002f;
        line.useWorldSpace = true;
        line.sharedMaterial = rayMaterial;
        line.enabled = false;
        return new Controller { node = node, anchor = anchor, line = line };
    }

    private void Update()
    {
        if (!initialized)
            return;

        FaceViewer();
        int previousHover = hoveredPlayerPosition;
        hoveredPlayerPosition = 0;
        bool acted = false;
        bool rotated = false;
        foreach (Controller controller in controllers)
        {
            InputDevice device = InputDevices.GetDeviceAtXRNode(controller.node);
            if (!device.isValid)
            {
                controller.line.enabled = false;
                controller.triggerHeld = false;
                controller.rotateHeld = false;
                continue;
            }

            Ray ray = new Ray(controller.anchor.position, controller.anchor.forward);
            int position;
            bool enemy;
            float distance;
            BoxCollider button;
            bool hasTarget = FindTarget(ray, out position, out enemy, out button, out distance);
            controller.line.enabled = true;
            controller.line.SetPosition(0, ray.origin);
            controller.line.SetPosition(1, ray.GetPoint(hasTarget ? distance : 3f));
            if (hasTarget && button == null && !enemy && gameManager.gameState == GameState.PlacingShip)
                hoveredPlayerPosition = position;

            bool rotate = device.TryGetFeatureValue(CommonUsages.primaryButton, out bool rotatePressed) && rotatePressed;
            bool trigger = device.TryGetFeatureValue(CommonUsages.triggerButton, out bool triggerPressed) && triggerPressed;
            if (!acted && rotate && !controller.rotateHeld && gameManager.gameState == GameState.PlacingShip)
            {
                horizontal = !horizontal;
                acted = true;
                rotated = true;
            }
            if (!acted && trigger && !controller.triggerHeld && hasTarget)
            {
                if (button == rotateCollider)
                {
                    horizontal = !horizontal;
                    rotated = true;
                }
                else if (button == restartCollider)
                {
                    horizontal = true;
                    gameManager.RestartGame();
                }
                else if (button != null)
                {
                    int grade = System.Array.IndexOf(gradeColliders, button);
                    int answer = System.Array.IndexOf(answerColliders, button);
                    if (grade >= 0)
                        gameManager.SelectGrade(grade);
                    else if (answer >= 0)
                        gameManager.SubmitAnswer(answer);
                }
                else if (!enemy && gameManager.gameState == GameState.PlacingShip)
                    gameManager.SubmitPlacement(position, horizontal);
                else if (enemy && gameManager.gameState == GameState.Attacking)
                    gameManager.FireAt(position);
                acted = true;
            }
            controller.triggerHeld = trigger;
            controller.rotateHeld = rotate;
        }
        if (previousHover != hoveredPlayerPosition || rotated)
            Refresh();
    }

    private bool FindTarget(Ray ray, out int position, out bool enemy, out BoxCollider button, out float distance)
    {
        position = 0;
        enemy = false;
        button = null;
        distance = 8f;
        bool found = false;

        if (rotateButton.activeSelf && rotateCollider.Raycast(ray, out RaycastHit rotateHit, distance))
        {
            button = rotateCollider;
            distance = rotateHit.distance;
            found = true;
        }
        if (restartButton.activeSelf && restartCollider.Raycast(ray, out RaycastHit restartHit, distance))
        {
            button = restartCollider;
            distance = restartHit.distance;
            found = true;
        }
        foreach (BoxCollider collider in gradeColliders)
        {
            if (collider.gameObject.activeSelf && collider.Raycast(ray, out RaycastHit hit, distance))
            {
                button = collider;
                distance = hit.distance;
                found = true;
            }
        }
        foreach (BoxCollider collider in answerColliders)
        {
            if (collider.gameObject.activeSelf && collider.Raycast(ray, out RaycastHit hit, distance))
            {
                button = collider;
                distance = hit.distance;
                found = true;
            }
        }
        if (gameManager.gameState == GameState.PlacingShip &&
            TryGridHit(playerGrid, ray, distance, out int playerPosition, out float playerDistance))
        {
            position = playerPosition;
            enemy = false;
            button = null;
            distance = playerDistance;
            found = true;
        }
        if (gameManager.gameState == GameState.Attacking &&
            TryGridHit(enemyGrid, ray, distance, out int enemyPosition, out float enemyDistance))
        {
            position = enemyPosition;
            enemy = true;
            button = null;
            distance = enemyDistance;
            found = true;
        }
        return found;
    }

    private static bool TryGridHit(Grid grid, Ray ray, float maxDistance, out int position, out float distance)
    {
        position = 0;
        Plane plane = new Plane(Vector3.up, new Vector3(0f, grid.bounds.max.y + 0.014f, 0f));
        if (!plane.Raycast(ray, out distance) || distance > maxDistance)
            return false;

        Vector3 point = ray.GetPoint(distance);
        float x = (point.x - grid.bounds.min.x) / grid.bounds.size.x;
        float z = (point.z - grid.bounds.min.z) / grid.bounds.size.z;
        if (x < 0f || x >= 1f || z < 0f || z >= 1f)
            return false;

        position = Mathf.FloorToInt(z * 10f) * 10 + Mathf.FloorToInt(x * 10f) + 1;
        return true;
    }

    private void FaceViewer()
    {
        Camera viewer = Camera.main;
        if (viewer == null)
            return;

        Vector3 direction = statusPanel.position - viewer.transform.position;
        if (direction.sqrMagnitude > 0.0001f)
            statusPanel.rotation = Quaternion.LookRotation(direction, Vector3.up);
        statusText.transform.SetPositionAndRotation(statusPanel.position - statusPanel.forward * 0.008f,
            statusPanel.rotation);

        PositionButton(rotateButton, 0f, -0.15f);
        PositionButton(restartButton, 0f, -0.15f);
        for (int grade = 0; grade < gradeButtons.Length; grade++)
        {
            int column = grade < 7 ? grade : grade - 7;
            int count = grade < 7 ? 7 : 6;
            PositionButton(gradeButtons[grade], (column - (count - 1) * 0.5f) * 0.14f,
                grade < 7 ? -0.15f : -0.22f);
        }
        for (int index = 0; index < answerButtons.Length; index++)
            PositionButton(answerButtons[index], (index - 1.5f) * 0.25f, -0.15f);
        FaceTitle(playerGrid, viewer.transform.position);
        FaceTitle(enemyGrid, viewer.transform.position);
    }

    private static void FaceTitle(Grid grid, Vector3 viewerPosition)
    {
        Vector3 direction = grid.title.transform.position - viewerPosition;
        if (direction.sqrMagnitude > 0.0001f)
            grid.title.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    private void PositionButton(GameObject button, float horizontalOffset, float verticalOffset)
    {
        button.transform.SetPositionAndRotation(statusPanel.position + statusPanel.right * horizontalOffset +
            statusPanel.up * verticalOffset -
            statusPanel.forward * 0.02f, statusPanel.rotation);
        Transform text = button.transform.GetChild(0);
        text.SetPositionAndRotation(button.transform.position - button.transform.forward * 0.01f,
            button.transform.rotation);
    }

    private void Refresh()
    {
        if (!initialized)
            return;

        statusText.text = gameManager.Status;
        if (gameManager.gameState == GameState.PlacingShip)
            statusText.text += "\nDirection: " + (horizontal ? "horizontal" : "vertical");
        rotateButton.SetActive(gameManager.gameState == GameState.PlacingShip);
        restartButton.SetActive(gameManager.gameState == GameState.GameOver);
        foreach (GameObject button in gradeButtons)
            button.SetActive(gameManager.gameState == GameState.SelectingDifficulty);
        for (int index = 0; index < answerButtons.Length; index++)
        {
            bool show = gameManager.gameState == GameState.SolvingProblem && gameManager.CurrentProblem != null;
            answerButtons[index].SetActive(show);
            if (show)
                answerLabels[index].text = gameManager.CurrentProblem.Choices[index].ToString();
        }

        List<int> preview = null;
        bool validPreview = false;
        if (hoveredPlayerPosition != 0 && gameManager.gameState == GameState.PlacingShip &&
            gameManager.currentShip != null)
        {
            validPreview = gameManager.gameBoard.ValidatePlacement(gameManager.currentShip,
                hoveredPlayerPosition, hoveredPlayerPosition, horizontal, out preview);
        }

        for (int position = 1; position <= 100; position++)
        {
            BoardPosition own = gameManager.gameBoard.GetPosition(position);
            BoardPosition opponent = gameManager.OpponentBoard.GetPosition(position);
            playerGrid.cells[position - 1].sharedMaterial = own.hasBeenAttacked
                ? (own.isOccupied ? hitMaterial : missMaterial)
                : (own.isOccupied ? shipMaterial : waterMaterial);
            enemyGrid.cells[position - 1].sharedMaterial = opponent.hasBeenAttacked
                ? (opponent.isOccupied ? hitMaterial : missMaterial)
                : enemyWaterMaterial;

            if (validPreview && preview.Contains(position))
                playerGrid.cells[position - 1].sharedMaterial = previewMaterial;
            else if (!validPreview && hoveredPlayerPosition == position &&
                     gameManager.gameState == GameState.PlacingShip)
                playerGrid.cells[position - 1].sharedMaterial = invalidMaterial;
        }
    }

    private void OnDestroy()
    {
        if (gameManager != null)
            gameManager.Changed -= Refresh;
        foreach (GameObject shipGroup in hiddenModelShips)
        {
            if (shipGroup != null)
                shipGroup.SetActive(true);
        }
        foreach (Material material in materials)
        {
            if (material != null)
                Destroy(material);
        }
    }
}
