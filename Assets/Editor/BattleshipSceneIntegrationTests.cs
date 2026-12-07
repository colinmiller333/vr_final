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
        VrInteractionManager interaction = start.GetComponent<VrInteractionManager>();
        Assert.IsNotNull(interaction);
        Assert.AreEqual(GameState.SelectingDifficulty, game.gameState);
        AssertButtonTarget(interaction, "gradeColliders", 12);
        Assert.IsTrue(game.SelectGrade(12));
        AssertGridTarget(interaction, "playerGrid", false);
        foreach (int position in new[] { 1, 11, 21, 31, 41 })
            Assert.IsTrue(game.SubmitPlacement(position, true));

        yield return null;
        int answer = 0;
        while (game.CurrentProblem.Choices[answer] != game.CurrentProblem.Answer)
            answer++;
        AssertButtonTarget(interaction, "answerColliders", answer);
        Assert.IsTrue(game.SubmitAnswer(answer));
        AssertGridTarget(interaction, "enemyGrid", true);
        Assert.IsTrue(game.FireAt(1));
        Assert.IsFalse(game.FireAt(1));
        game.RestartGame();
        Assert.AreEqual(GameState.SelectingDifficulty, game.gameState);
        yield return new ExitPlayMode();
    }

    private static void AssertButtonTarget(VrInteractionManager interaction, string name, int index)
    {
        BoxCollider[] buttons = (BoxCollider[])typeof(VrInteractionManager).GetField(name,
            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(interaction);
        BoxCollider button = buttons[index];
        Physics.SyncTransforms();
        object[] args = { new Ray(button.transform.position - button.transform.forward,
            button.transform.forward), 0, false, null, 0f };
        Assert.IsTrue((bool)typeof(VrInteractionManager).GetMethod("FindTarget",
            BindingFlags.NonPublic | BindingFlags.Instance).Invoke(interaction, args));
        Assert.AreSame(button, args[3]);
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
}
#endif
