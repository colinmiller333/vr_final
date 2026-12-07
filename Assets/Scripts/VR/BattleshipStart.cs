using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using TMPro;
using UnityEngine;

public class BattleshipStart : MonoBehaviour
{
    [SerializeField] private GameObject battleshipModel;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Transform leftController;
    [SerializeField] private Transform rightController;
    [SerializeField] private Material uiMaterial;

    private readonly List<PokeInteractable> touchTargets = new List<PokeInteractable>();
    private bool started;

    private void Start()
    {
        if (battleshipModel == null || gameManager == null || gameManager.gameBoard == null ||
            leftController == null || rightController == null || uiMaterial == null)
        {
            Debug.LogError("Battleship start requires the model, game manager, board, controller anchors, and UI material.", this);
            return;
        }

        Renderer[] renderers = battleshipModel.GetComponentsInChildren<Renderer>(true);
        foreach (string partName in new[] { "Cube.007__0", "Cube.008__0" })
        {
            Renderer boardRenderer = System.Array.Find(renderers, renderer => renderer.name == partName);
            if (boardRenderer == null)
            {
                Debug.LogError("Battleship model is missing the board renderer " + partName, this);
                continue;
            }

            CreateTouchTarget(boardRenderer.bounds);
        }
    }

    private void CreateTouchTarget(Bounds bounds)
    {
        if (bounds.size.x <= 0f || bounds.size.z <= 0f)
        {
            Debug.LogError("Battleship board has invalid bounds for touch interaction.", this);
            return;
        }

        GameObject target = new GameObject("Battleship Touch Target");
        target.transform.SetParent(transform, false);
        target.transform.SetPositionAndRotation(
            new Vector3(bounds.center.x, bounds.max.y + 0.005f, bounds.center.z),
            Quaternion.LookRotation(Vector3.up, Vector3.forward));

        PlaneSurface plane = target.AddComponent<PlaneSurface>();
        plane.Facing = PlaneSurface.NormalFacing.Forward;
        BoundsClipper clipper = target.AddComponent<BoundsClipper>();
        clipper.Size = new Vector3(bounds.size.x, bounds.size.z, 0.1f);
        ClippedPlaneSurface surface = target.AddComponent<ClippedPlaneSurface>();
        surface.InjectAllClippedPlaneSurface(plane, new[] { clipper });
        PokeInteractable poke = target.AddComponent<PokeInteractable>();
        poke.InjectAllPokeInteractable(surface);
        poke.WhenStateChanged += OnTouchStateChanged;
        touchTargets.Add(poke);

        GameObject labelObject = new GameObject("Battleship Status");
        labelObject.transform.SetParent(target.transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 0f, 0.01f);
        labelObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 0.15f;
        label.color = Color.yellow;
        label.rectTransform.sizeDelta = new Vector2(bounds.size.x, bounds.size.z);
        label.text = "TOUCH TO START";
    }

    private void OnTouchStateChanged(InteractableStateChangeArgs args)
    {
        if (started || args.NewState != InteractableState.Select)
            return;

        gameManager.gameObject.SetActive(true);
        gameManager.StartGame();
        if (!gameManager.gameBoard.isInitialized || gameManager.gameState != GameState.SelectingDifficulty)
        {
            Debug.LogError("Battleship could not start.", this);
            return;
        }

        GameObject gameplay = new GameObject("Battleship Gameplay");
        gameplay.transform.SetParent(transform, false);
        VrInteractionManager interaction = gameplay.AddComponent<VrInteractionManager>();
        if (!interaction.Initialize(gameManager, battleshipModel, leftController, rightController, uiMaterial, ExitGame))
        {
            Destroy(gameplay);
            gameManager.gameObject.SetActive(false);
            return;
        }

        started = true;
        foreach (PokeInteractable target in touchTargets)
            target.gameObject.SetActive(false);
    }

    private void ExitGame()
    {
        started = false;
        gameManager.gameObject.SetActive(false);
        foreach (PokeInteractable target in touchTargets)
            target.gameObject.SetActive(true);
    }

    private void OnDestroy()
    {
        foreach (PokeInteractable target in touchTargets)
        {
            if (target != null)
                target.WhenStateChanged -= OnTouchStateChanged;
        }
    }
}
