using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

public class VrInteractionManager : MonoBehaviour
{
    private enum PendingAction { None, Exit, Grades }

    private sealed class Grid
    {
        public Bounds bounds;
        public Vector3 center;
        public Vector3 right;
        public Vector3 up;
        public Vector3 normal;
        public float width;
        public float height;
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
    private GameObject gradeMenuButton;
    private GameObject exitButton;
    private GameObject confirmButton;
    private GameObject cancelButton;
    private BoxCollider rotateCollider;
    private BoxCollider restartCollider;
    private BoxCollider gradeMenuCollider;
    private BoxCollider exitCollider;
    private BoxCollider confirmCollider;
    private BoxCollider cancelCollider;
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
    private System.Action exitGame;
    private PendingAction pendingAction;

    public bool Initialize(GameManager manager, GameObject model, Transform leftController, Transform rightController,
        Material materialTemplate, System.Action onExit)
    {
        if (manager == null || manager.gameBoard == null || manager.OpponentBoard == null ||
            model == null || leftController == null || rightController == null || materialTemplate == null ||
            onExit == null)
        {
            Debug.LogError("Battleship VR requires both boards, the model, and both controller anchors.", this);
            return false;
        }

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        Renderer first = System.Array.Find(renderers, renderer => renderer.name == "Cube.007__0");
        Renderer second = System.Array.Find(renderers, renderer => renderer.name == "Cube.008__0");
        Renderer firstVertical = System.Array.Find(renderers, renderer => renderer.name == "Cube.010__0");
        Renderer secondVertical = System.Array.Find(renderers, renderer => renderer.name == "Cube.011__0");
        if (first == null || second == null || firstVertical == null || secondVertical == null)
        {
            Debug.LogError("Battleship VR could not find both board surfaces.", this);
            return false;
        }

        Camera viewer = Camera.main;
        if (viewer == null)
        {
            Debug.LogError("Battleship VR requires a main camera.", this);
            return false;
        }

        bool firstIsPlayer = (first.bounds.center - viewer.transform.position).sqrMagnitude <=
                             (second.bounds.center - viewer.transform.position).sqrMagnitude;
        Bounds playerBounds = firstIsPlayer ? first.bounds : second.bounds;
        Bounds enemyBounds = firstIsPlayer ? secondVertical.bounds : firstVertical.bounds;
        if (playerBounds.size.x <= 0f || playerBounds.size.z <= 0f ||
            enemyBounds.size.y <= 0f || enemyBounds.size.z <= 0f ||
            enemyBounds.size.x >= enemyBounds.size.z)
        {
            Debug.LogError("Battleship VR board surfaces have invalid dimensions or orientation.", this);
            return false;
        }
        gameManager = manager;
        exitGame = onExit;
        CreateMaterials(materialTemplate);
        playerGrid = CreateGrid(playerBounds, "YOUR FLEET", false, viewer.transform.position);
        enemyGrid = CreateGrid(enemyBounds, "ENEMY", true, viewer.transform.position);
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

    private Grid CreateGrid(Bounds bounds, string title, bool vertical, Vector3 viewerPosition)
    {
        Grid grid = new Grid { bounds = bounds };
        grid.normal = vertical
            ? (viewerPosition.x >= bounds.center.x ? Vector3.right : Vector3.left)
            : Vector3.up;
        grid.right = vertical ? Vector3.Cross(grid.normal, Vector3.up) : Vector3.right;
        grid.up = vertical ? Vector3.up : Vector3.forward;
        grid.width = vertical ? bounds.size.z : bounds.size.x;
        grid.height = vertical ? bounds.size.y : bounds.size.z;
        grid.center = bounds.center + grid.normal *
            ((vertical ? bounds.extents.x : bounds.extents.y) + 0.001f);
        float width = grid.width / 10f;
        float height = grid.height / 10f;
        Quaternion rotation = Quaternion.LookRotation(grid.up, grid.normal);

        for (int row = 0; row < 10; row++)
        {
            for (int column = 0; column < 10; column++)
            {
                GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.name = title + " " + (char)('A' + row) + (column + 1);
                tile.transform.SetParent(transform, false);
                tile.transform.SetPositionAndRotation(grid.center +
                    grid.right * ((column + 0.5f) * width - grid.width * 0.5f) +
                    grid.up * ((row + 0.5f) * height - grid.height * 0.5f), rotation);
                tile.transform.localScale = new Vector3(width * 0.93f, 0.001f, height * 0.93f);
                Destroy(tile.GetComponent<Collider>());
                grid.cells[row * 10 + column] = tile.GetComponent<Renderer>();
            }
        }

        for (int index = 0; index < 10; index++)
        {
            CreateGridLabel(((char)('A' + index)).ToString(),
                grid.center + grid.right * (-grid.width * 0.5f - width * 0.45f) +
                grid.up * ((index + 0.5f) * height - grid.height * 0.5f) +
                grid.normal * 0.001f, width, height, rotation);
            CreateGridLabel((index + 1).ToString(),
                grid.center + grid.right * ((index + 0.5f) * width - grid.width * 0.5f) +
                grid.up * (-grid.height * 0.5f - height * 0.45f) +
                grid.normal * 0.001f, width, height, rotation);
        }

        GameObject titleObject = new GameObject(title + " Label");
        titleObject.transform.SetParent(transform, false);
        float labelScale = Mathf.Min(grid.width, grid.height) / 0.15f;
        titleObject.transform.position = grid.center + grid.up * (grid.height * 0.5f + 0.025f * labelScale) +
            grid.normal * 0.005f;
        grid.title = titleObject.AddComponent<TextMeshPro>();
        grid.title.text = title;
        grid.title.fontSize = 0.08f * labelScale;
        grid.title.alignment = TextAlignmentOptions.Center;
        grid.title.color = Color.yellow;
        grid.title.rectTransform.sizeDelta = new Vector2(grid.width, 0.04f * labelScale);
        return grid;
    }

    private void CreateGridLabel(string text, Vector3 position, float width, float height, Quaternion rotation)
    {
        GameObject labelObject = new GameObject("Coordinate " + text);
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.position = position;
        labelObject.transform.rotation = rotation * Quaternion.Euler(90f, 0f, 0f);
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        label.text = text;
        label.fontSize = 0.04f * Mathf.Min(width, height) / 0.015f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(width, height);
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
        gradeMenuButton = CreateButton("GRADES", out gradeMenuCollider);
        exitButton = CreateButton("EXIT", out exitCollider);
        confirmButton = CreateButton("YES", out confirmCollider);
        cancelButton = CreateButton("NO", out cancelCollider);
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
            if (!acted && rotate && !controller.rotateHeld && pendingAction == PendingAction.None &&
                gameManager.gameState == GameState.PlacingShip)
            {
                horizontal = !horizontal;
                acted = true;
                rotated = true;
            }
            if (!acted && trigger && !controller.triggerHeld && hasTarget)
            {
                if (button != null)
                {
                    rotated = button == rotateCollider;
                    ActivateButton(button);
                    if (!initialized)
                        return;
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

    private void ActivateButton(BoxCollider button)
    {
        if (pendingAction != PendingAction.None)
        {
            if (button == cancelCollider)
            {
                pendingAction = PendingAction.None;
                Refresh();
            }
            else if (button == confirmCollider)
            {
                PendingAction confirmed = pendingAction;
                pendingAction = PendingAction.None;
                if (confirmed == PendingAction.Exit)
                {
                    initialized = false;
                    gameObject.SetActive(false);
                    exitGame();
                    Destroy(gameObject);
                }
                else
                {
                    horizontal = true;
                    hoveredPlayerPosition = 0;
                    gameManager.RestartGame();
                }
            }
            return;
        }

        if (button == rotateCollider)
            horizontal = !horizontal;
        else if (button == restartCollider)
        {
            horizontal = true;
            hoveredPlayerPosition = 0;
            gameManager.RestartGame();
        }
        else if (button == exitCollider || button == gradeMenuCollider)
        {
            pendingAction = button == exitCollider ? PendingAction.Exit : PendingAction.Grades;
            Refresh();
        }
        else
        {
            int grade = System.Array.IndexOf(gradeColliders, button);
            int answer = System.Array.IndexOf(answerColliders, button);
            if (grade >= 0)
                gameManager.SelectGrade(grade);
            else if (answer >= 0)
                gameManager.SubmitAnswer(answer);
        }
    }

    private bool FindTarget(Ray ray, out int position, out bool enemy, out BoxCollider button, out float distance)
    {
        position = 0;
        enemy = false;
        button = null;
        distance = 8f;
        bool found = false;

        if (pendingAction != PendingAction.None)
        {
            if (confirmCollider.Raycast(ray, out RaycastHit confirmHit, distance))
            {
                button = confirmCollider;
                distance = confirmHit.distance;
                found = true;
            }
            if (cancelCollider.Raycast(ray, out RaycastHit cancelHit, distance))
            {
                button = cancelCollider;
                distance = cancelHit.distance;
                found = true;
            }
            return found;
        }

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
        if (gradeMenuButton.activeSelf && gradeMenuCollider.Raycast(ray, out RaycastHit gradeMenuHit, distance))
        {
            button = gradeMenuCollider;
            distance = gradeMenuHit.distance;
            found = true;
        }
        if (exitButton.activeSelf && exitCollider.Raycast(ray, out RaycastHit exitHit, distance))
        {
            button = exitCollider;
            distance = exitHit.distance;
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
        Plane plane = new Plane(grid.normal, grid.center + grid.normal * 0.0005f);
        if (!plane.Raycast(ray, out distance) || distance > maxDistance)
            return false;

        Vector3 point = ray.GetPoint(distance);
        Vector3 offset = point - grid.center;
        float x = Vector3.Dot(offset, grid.right) / grid.width + 0.5f;
        float z = Vector3.Dot(offset, grid.up) / grid.height + 0.5f;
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
        PositionButton(gradeMenuButton, -0.36f, 0.16f);
        PositionButton(exitButton, 0.36f, 0.16f);
        PositionButton(confirmButton, -0.13f, -0.15f);
        PositionButton(cancelButton, 0.13f, -0.15f);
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

        bool confirming = pendingAction != PendingAction.None;
        statusText.text = confirming
            ? (pendingAction == PendingAction.Exit ? "Exit the game?" : "Return to grade selection?") +
              "\nYour progress will be lost."
            : gameManager.Status;
        if (!confirming && gameManager.gameState == GameState.PlacingShip)
            statusText.text += "\nDirection: " + (horizontal ? "horizontal" : "vertical");
        rotateButton.SetActive(!confirming && gameManager.gameState == GameState.PlacingShip);
        restartButton.SetActive(!confirming && gameManager.gameState == GameState.GameOver);
        gradeMenuButton.SetActive(!confirming && gameManager.gameState != GameState.SelectingDifficulty);
        exitButton.SetActive(!confirming);
        confirmButton.SetActive(confirming);
        cancelButton.SetActive(confirming);
        foreach (GameObject button in gradeButtons)
            button.SetActive(!confirming && gameManager.gameState == GameState.SelectingDifficulty);
        for (int index = 0; index < answerButtons.Length; index++)
        {
            bool show = !confirming && gameManager.gameState == GameState.SolvingProblem &&
                        gameManager.CurrentProblem != null;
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
