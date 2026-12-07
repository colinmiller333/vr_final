#if UNITY_INCLUDE_TESTS
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Oculus.Interaction;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public class BattleshipSceneIntegrationTests
{
    [UnityTest]
    public IEnumerator NewModelSupportsStartingAndTargetingBothGrids()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/battleship.unity");
        yield return new EnterPlayMode();
        yield return null;

        BattleshipStart start = Object.FindFirstObjectByType<BattleshipStart>();
        GameObject model = GameObject.Find("tablero_de_battleship (1)");
        Assert.IsNotNull(start);
        Assert.IsNotNull(model);
        Assert.AreSame(model, typeof(BattleshipStart).GetField("battleshipModel",
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(start));
        Assert.AreEqual(2, start.GetComponentsInChildren<PokeInteractable>().Length);
        typeof(BattleshipStart).GetMethod("OnTouchStateChanged",
            BindingFlags.NonPublic | BindingFlags.Instance).Invoke(start, new object[] {
                new InteractableStateChangeArgs(InteractableState.Hover, InteractableState.Select) });
        yield return null;

        GameManager game = Object.FindFirstObjectByType<GameManager>();
        VrInteractionManager interaction = start.GetComponentInChildren<VrInteractionManager>();
        Assert.IsNotNull(interaction);
        Assert.AreEqual(GameState.SelectingDifficulty, game.gameState);
        AssertButtonTarget(interaction, "gradeColliders", 12);
        Assert.IsTrue(game.SelectGrade(12));
        AssertGridTarget(interaction, "playerGrid", false);
        AssertGridMatchesSurface(interaction, "playerGrid", model, "Cube.007__0");
        AssertGridMatchesSurface(interaction, "enemyGrid", model, "Cube.011__0");
        foreach (int position in new[] { 1, 21, 41, 61, 81 })
            Assert.IsTrue(game.SubmitPlacement(position, true));

        yield return null;
        int answer = 0;
        while (game.CurrentProblem.Choices[answer] != game.CurrentProblem.Answer)
            answer++;
        AssertButtonTarget(interaction, "answerColliders", answer);
        Assert.IsTrue(game.SubmitAnswer(answer));
        AssertGridTarget(interaction, "enemyGrid", true);
        AssertNamedButtonTarget(interaction, "gradeMenuCollider");
        ActivateButton(interaction, "gradeMenuCollider");
        StringAssert.Contains("grade selection", GetStatusText(interaction));
        StringAssert.Contains("progress will be lost", GetStatusText(interaction));
        Assert.AreEqual(GameState.Attacking, game.gameState);
        Assert.AreEqual(5, game.gameBoard.PlacedShipCount);
        AssertGridBlocked(interaction, "enemyGrid");
        yield return null;
        AssertNamedButtonTarget(interaction, "confirmCollider");
        AssertNamedButtonTarget(interaction, "cancelCollider");
        ActivateButton(interaction, "cancelCollider");
        Assert.AreEqual(GameState.Attacking, game.gameState);
        AssertGridTarget(interaction, "enemyGrid", true);
        Assert.IsTrue(game.FireAt(1));
        Assert.IsFalse(game.FireAt(1));

        MathProblem question = game.CurrentProblem;
        AssertNamedButtonTarget(interaction, "exitCollider");
        ActivateButton(interaction, "exitCollider");
        StringAssert.Contains("Exit the game?", GetStatusText(interaction));
        StringAssert.Contains("progress will be lost", GetStatusText(interaction));
        Assert.IsTrue(game.gameObject.activeSelf);
        Assert.AreSame(question, game.CurrentProblem);
        Assert.IsTrue(game.OpponentBoard.GetPosition(1).hasBeenAttacked);
        yield return null;
        AssertNamedButtonTarget(interaction, "cancelCollider");
        ActivateButton(interaction, "cancelCollider");
        Assert.AreSame(question, game.CurrentProblem);
        Assert.AreEqual(5, game.gameBoard.PlacedShipCount);

        AssertNamedButtonTarget(interaction, "gradeMenuCollider");
        ActivateButton(interaction, "gradeMenuCollider");
        Assert.AreSame(question, game.CurrentProblem);
        yield return null;
        AssertNamedButtonTarget(interaction, "confirmCollider");
        ActivateButton(interaction, "confirmCollider");
        Assert.AreEqual(GameState.SelectingDifficulty, game.gameState);
        Assert.AreEqual(0, game.gameBoard.PlacedShipCount);
        yield return null;
        AssertNamedButtonTarget(interaction, "exitCollider");
        ActivateButton(interaction, "exitCollider");
        Assert.IsTrue(game.gameObject.activeSelf);
        yield return null;
        AssertNamedButtonTarget(interaction, "confirmCollider");
        ActivateButton(interaction, "confirmCollider");
        yield return null;
        Assert.IsFalse(game.gameObject.activeSelf);
        Assert.IsNull(start.GetComponentInChildren<VrInteractionManager>());
        Assert.AreEqual(2, start.GetComponentsInChildren<PokeInteractable>().Length);
        typeof(BattleshipStart).GetMethod("OnTouchStateChanged",
            BindingFlags.NonPublic | BindingFlags.Instance).Invoke(start, new object[] {
                new InteractableStateChangeArgs(InteractableState.Hover, InteractableState.Select) });
        yield return null;
        Assert.IsTrue(game.gameObject.activeSelf);
        Assert.AreEqual(GameState.SelectingDifficulty, game.gameState);
        Assert.AreEqual(0, game.gameBoard.PlacedShipCount);
        Assert.IsNotNull(start.GetComponentInChildren<VrInteractionManager>());
        yield return new ExitPlayMode();
    }

    private static void ActivateButton(VrInteractionManager interaction, string name)
    {
        BoxCollider button = (BoxCollider)typeof(VrInteractionManager).GetField(name,
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(interaction);
        typeof(VrInteractionManager).GetMethod("ActivateButton",
            BindingFlags.NonPublic | BindingFlags.Instance).Invoke(interaction, new object[] { button });
    }

    private static string GetStatusText(VrInteractionManager interaction)
    {
        return ((TMPro.TMP_Text)typeof(VrInteractionManager).GetField("statusText",
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(interaction)).text;
    }

    private static void AssertNamedButtonTarget(VrInteractionManager interaction, string name)
    {
        BoxCollider button = (BoxCollider)typeof(VrInteractionManager).GetField(name,
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(interaction);
        AssertButtonTarget(interaction, button);
    }

    private static void AssertButtonTarget(VrInteractionManager interaction, string name, int index)
    {
        BoxCollider[] buttons = (BoxCollider[])typeof(VrInteractionManager).GetField(name,
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(interaction);
        AssertButtonTarget(interaction, buttons[index]);
    }

    private static void AssertButtonTarget(VrInteractionManager interaction, BoxCollider button)
    {
        Physics.SyncTransforms();
        object[] args = { new Ray(button.transform.position - button.transform.forward,
            button.transform.forward), 0, false, null, 0f };
        Assert.IsTrue((bool)typeof(VrInteractionManager).GetMethod("FindTarget",
            BindingFlags.NonPublic | BindingFlags.Instance).Invoke(interaction, args));
        Assert.AreSame(button, args[3]);
    }

    private static void AssertGridMatchesSurface(VrInteractionManager interaction, string name,
        GameObject model, string surfaceName)
    {
        object grid = typeof(VrInteractionManager).GetField(name,
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(interaction);
        Bounds actual = (Bounds)grid.GetType().GetField("bounds").GetValue(grid);
        Renderer surface = System.Array.Find(model.GetComponentsInChildren<Renderer>(true),
            renderer => renderer.name == surfaceName);
        Assert.IsNotNull(surface);
        Assert.That(Vector3.Distance(actual.center, surface.bounds.center), Is.LessThan(0.001f));
        Assert.That(Vector3.Distance(actual.size, surface.bounds.size), Is.LessThan(0.001f));
    }

    private static void AssertGridTarget(VrInteractionManager interaction, string name, bool enemy)
    {
        object grid = typeof(VrInteractionManager).GetField(name,
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(interaction);
        Renderer[] cells = (Renderer[])grid.GetType().GetField("cells").GetValue(grid);
        Vector3 normal = (Vector3)grid.GetType().GetField("normal").GetValue(grid);
        Assert.AreEqual(100, cells.Length);
        Assert.That(Vector3.Dot(normal, enemy ? Vector3.right : Vector3.up), Is.GreaterThan(0.99f));
        foreach (int index in new[] { 0, 99 })
        {
            Vector3 point = cells[index].transform.position;
            object[] args = { new Ray(point + normal, -normal), 0, false, null, 0f };
            Assert.IsTrue((bool)typeof(VrInteractionManager).GetMethod("FindTarget",
                BindingFlags.NonPublic | BindingFlags.Instance).Invoke(interaction, args));
            Assert.AreEqual(index + 1, args[1]);
            Assert.AreEqual(enemy, args[2]);
        }
    }

    private static void AssertGridBlocked(VrInteractionManager interaction, string name)
    {
        object grid = typeof(VrInteractionManager).GetField(name,
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(interaction);
        Renderer[] cells = (Renderer[])grid.GetType().GetField("cells").GetValue(grid);
        Vector3 normal = (Vector3)grid.GetType().GetField("normal").GetValue(grid);
        object[] args = { new Ray(cells[0].transform.position + normal, -normal), 0, false, null, 0f };
        bool found = (bool)typeof(VrInteractionManager).GetMethod("FindTarget",
            BindingFlags.NonPublic | BindingFlags.Instance).Invoke(interaction, args);
        Assert.IsTrue(!found || args[3] != null);
    }
}
#endif
