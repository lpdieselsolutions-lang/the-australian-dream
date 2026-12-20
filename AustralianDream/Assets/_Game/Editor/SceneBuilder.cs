using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AD.EditorTools
{
    /// Menu: Australian Dream > Build Game2D Scene.
    /// Makes the (almost empty) scene the 2D chapters run in. The level itself is built
    /// from the chapter JSON files when you press Play.
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Game2D.unity";

        [MenuItem("Australian Dream/Build Game2D Scene")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.1f, 0.14f);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraFollow2D>();

            new GameObject("Game").AddComponent<GameManager>();

            EditorSceneManager.SaveScene(scene, ScenePath);

            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("Game2D scene built and set as the first scene.");
        }
    }
}
