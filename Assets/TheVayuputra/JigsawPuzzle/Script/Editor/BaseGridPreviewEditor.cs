using JigsawPuzzleGame;
using UnityEditor;
using UnityEngine;

public abstract class BaseGridPreviewEditor : Editor
{
    private const float TargetAspect = 9f / 16f;
    private const float AspectTolerance = 0.005f;

    protected void DrawImagePreviewWithGrid(Sprite sprite, int gridX, int gridY)
    {
        if (sprite != null)
            DrawImagePreviewWithGrid(sprite.texture, gridX, gridY);
    }

    protected void DrawImagePreviewWithGrid(Texture2D texture, int gridX, int gridY)
    {
        if (texture == null)
            return;

        float imageAspect = (float)texture.width / texture.height;

        bool isValidAspect = Mathf.Abs(imageAspect - TargetAspect) < AspectTolerance;

        // 🚨 Show error if not 9:16
        if (!isValidAspect)
        {
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                $"Image aspect ratio must be 9:16.\nCurrent ratio: {texture.width}:{texture.height}",
                MessageType.Error);
        }

        EditorGUILayout.Space();

        float inspectorWidth = EditorGUIUtility.currentViewWidth - 40f;
        float previewHeight = inspectorWidth * (texture.height / (float)texture.width);

        Rect rect = GUILayoutUtility.GetRect(inspectorWidth, previewHeight);

        GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);

        // Draw grid only if aspect is valid
        if (!isValidAspect)
            return;

        Handles.BeginGUI();
        Handles.color = Color.white;

        float cellWidth = rect.width / gridX;
        float cellHeight = rect.height / gridY;

        // Vertical lines
        for (int x = 1; x < gridX; x++)
        {
            float xPos = rect.x + cellWidth * x;
            Handles.DrawLine(
                new Vector3(xPos, rect.y),
                new Vector3(xPos, rect.y + rect.height));
        }

        // Horizontal lines
        for (int y = 1; y < gridY; y++)
        {
            float yPos = rect.y + cellHeight * y;
            Handles.DrawLine(
                new Vector3(rect.x, yPos),
                new Vector3(rect.x + rect.width, yPos));
        }

        Handles.EndGUI();
    }
}

[CustomEditor(typeof(Level))]
public class LevelEditor : BaseGridPreviewEditor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        Level level = (Level)target;

        GUILayout.Space(15);
        DrawImagePreviewWithGrid(LevelPictureFiles.Preview(level), level.gridSizeX, level.gridSizeY);
    }
}

[CustomEditor(typeof(LevelCollection))]
public class LevelCollectionEditor : BaseGridPreviewEditor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        LevelCollection collection = (LevelCollection)target;

        GUILayout.Space(15);
        DrawImagePreviewWithGrid(collection.collectionImage, collection.gridSizeX, collection.gridSizeY);
    }
}
