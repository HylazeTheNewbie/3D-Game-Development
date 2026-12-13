using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-click setup for the "talk to the boss before the fight" feature.
// Menu: Tools > Boss Intro > Set Up Boss Scene
public static class BossIntroSetup
{
    private const string ScenePath = "Assets/Scenes/BossScene.unity";
    private const string InteractionPrefabPath = "Assets/Prefab/Interaction/InteractionSystem.prefab";
    private const string BossName = "BossMutant";

    [MenuItem("Tools/Boss Intro/Force Recompile Scripts")]
    public static void ForceRecompile()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(
            UnityEditor.Compilation.RequestScriptCompilationOptions.CleanBuildCache);
    }

    [MenuItem("Tools/Boss Intro/Set Up Boss Scene")]
    public static void SetUp()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        GameObject boss = GameObject.Find(BossName);
        if (!boss)
        {
            EditorUtility.DisplayDialog("Boss Intro", "Could not find '" + BossName + "' in BossScene.", "OK");
            return;
        }

        // Talk prompt + dialogue box UI
        if (!Object.FindAnyObjectByType<MessageBox>(FindObjectsInactive.Include))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InteractionPrefabPath);
            if (prefab)
            {
                var ui = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Undo.RegisterCreatedObjectUndo(ui, "Add InteractionSystem");
            }
            else Debug.LogError("[BossIntroSetup] Missing prefab: " + InteractionPrefabPath);
        }

        var interactable = boss.GetComponent<Interactable>();
        if (!interactable) interactable = Undo.AddComponent<Interactable>(boss);
        interactable.itemName = "Mutant Boss";
        interactable.range = 8f;

        var dialogue = boss.GetComponent<DialogueLines>();
        if (!dialogue) dialogue = Undo.AddComponent<DialogueLines>(boss);
        if (dialogue.lines == null || dialogue.lines.Length == 0)
        {
            dialogue.speakerName = "Mutant Boss";
            dialogue.lines = new[]
            {
                "So... the little white blood cell finally made it here.",
                "Every wound you sealed, every bacterium you destroyed... I felt all of it.",
                "This body belongs to us now. My caves will keep sending my children after you.",
                "If you want to save your host, you will have to get through me first.",
                "Enough talk. Let the infection begin!"
            };
        }

        System.Type controllerType = null;
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            controllerType = asm.GetType("BossIntroController");
            if (controllerType != null) break;
        }
        if (controllerType == null)
            Debug.LogError("[BossIntroSetup] BossIntroController script is not compiled yet. Fix compile errors, then run this again.");
        else if (!boss.GetComponent(controllerType))
            Undo.AddComponent(boss, controllerType);

        EditorUtility.SetDirty(boss);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = boss;
        Debug.Log("[BossIntroSetup] Boss intro set up and BossScene saved.");
    }
}
