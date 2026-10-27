using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AbstractMapGenerator), true)]
public class RandomMapGeneratorEditor : Editor
{
    private AbstractMapGenerator generator;

    private void Awake()
    {
        generator = (AbstractMapGenerator)target;
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Generator Actions", EditorStyles.boldLabel);

        if (GUILayout.Button("Generate Map / Obstacles", GUILayout.Height(30)))
        {
            Undo.RecordObject(generator, "Generate Map");
            generator.GenerateMap();
        }

        if (GUILayout.Button("Clear Map / Obstacles", GUILayout.Height(25)))
        {
            Undo.RecordObject(generator, "Clear Map");
            if (generator is ArenaObstacleGenerator arenaGen)
            {
                arenaGen.ClearObstacles();
            }
            else
            {
                var visualizer = generator.GetComponent<TileMapVisualizer>();
                if (visualizer != null)
                {
                    visualizer.Clear();
                }
            }
        }
    }
}
