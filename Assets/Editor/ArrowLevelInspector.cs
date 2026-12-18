using System;
using System.Collections.Generic;
using System.IO;
using MazeOut;
using MazeOut.EditorTools;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ArrowLevel))]
public sealed class ArrowLevelInspector : Editor
{
    static readonly Color Ink = new Color(.08f, .21f, .32f);
    static readonly Color Teal = new Color(0, .63f, .49f);
    static readonly string[] Modes = { "Arrow", "Wall", "Erase" };
    ArrowLevel Level => (ArrowLevel)target;
    GridStroke stroke;
    int mode, capture;
    bool details;

    void OnEnable() => Undo.undoRedoPerformed += Cancel;
    void OnDisable()
    {
        Undo.undoRedoPerformed -= Cancel;
        Cancel();
    }

    void Cancel()
    {
        if (capture != 0 && GUIUtility.hotControl == capture) GUIUtility.hotControl = 0;
        capture = 0;
        stroke = null;
        Repaint();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var difficulty = serializedObject.FindProperty("difficulty");
        EditorGUILayout.LabelField("Difficulty", EditorStyles.boldLabel);
        difficulty.enumValueIndex = GUILayout.Toolbar(difficulty.enumValueIndex, difficulty.enumDisplayNames);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("timeLimitSeconds"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("width"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("height"));
        if (serializedObject.ApplyModifiedProperties()) Cancel();
        JsonControls();

        mode = GUILayout.Toolbar(mode, Modes);
        EditorGUILayout.HelpBox("Drag from tail to head. Retrace to shorten. Escape cancels. Right-click removes a path or wall.", MessageType.None);
        var level = Level;
        if (level.width < 1 || level.height < 1) return;
        float size = Mathf.Min((EditorGUIUtility.currentViewWidth - 48f) / level.width, 500f / level.height);
        size = Mathf.Max(.1f, size);
        var area = GUILayoutUtility.GetRect(1, size * level.height, GUILayout.ExpandWidth(true));
        var board = new Rect(area.center.x - size * level.width / 2, area.y, size * level.width, area.height);
        int id = GUIUtility.GetControlID(FocusType.Passive, board);
        if (Event.current.type == EventType.Repaint) Paint(board, size);
        HandleInput(board, size, id);

        EditorGUILayout.LabelField($"{level.arrows.Length} arrows    {level.walls.Length} walls");
        try
        {
            int moves = level.ValidateSolution();
            EditorGUILayout.HelpBox($"Solvable   •   Minimum moves: {moves}", MessageType.Info);
        }
        catch (ArgumentException error)
        {
            EditorGUILayout.HelpBox(error.Message, MessageType.Warning);
        }

        details = EditorGUILayout.Foldout(details, "Edit coordinates", true);
        if (!details) return;
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("walls"), true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("arrows"), true);
        serializedObject.ApplyModifiedProperties();
    }

    void JsonControls()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Level JSON", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Export JSON")) Transfer(false, false);
            if (GUILayout.Button("Import JSON")) Transfer(true, false);
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Copy JSON")) Transfer(false, true);
            if (GUILayout.Button("Paste JSON")) Transfer(true, true);
        }
        EditorGUILayout.Space();
    }

    void Transfer(bool importing, bool clipboard)
    {
        try
        {
            string path = null;
            if (!clipboard)
            {
                path = importing ? EditorUtility.OpenFilePanel("Import level", "", "json") :
                    EditorUtility.SaveFilePanel("Export level", "", Level.name, "json");
                if (string.IsNullOrEmpty(path)) return;
                if (!string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Choose a .json file.");
            }
            if (importing)
            {
                var data = ArrowLevelJson.ParseValidated(clipboard ? EditorGUIUtility.systemCopyBuffer : File.ReadAllText(path));
                if (!EditorUtility.DisplayDialog("Import level",
                    $"Replace the layout and timer in {Level.name}? Its name and play order will stay the same.",
                    "Import", "Cancel")) return;
                Cancel();
                Change("Import level JSON", () => data.ApplyTo(Level));
                serializedObject.Update();
            }
            else
            {
                var json = ArrowLevelJson.Export(Level);
                if (clipboard) EditorGUIUtility.systemCopyBuffer = json;
                else File.WriteAllText(path, json);
            }
        }
        catch (Exception error) when (!(error is ExitGUIException))
        {
            EditorUtility.DisplayDialog("Level JSON error", error.Message, "OK");
        }
        GUIUtility.ExitGUI();
    }

    void HandleInput(Rect board, float size, int id)
    {
        var e = Event.current;
        var level = Level;
        var cell = Vector2Int.FloorToInt((e.mousePosition - board.position) / size);
        bool inside = board.Contains(e.mousePosition) && cell.x >= 0 && cell.y >= 0 &&
            cell.x < level.width && cell.y < level.height;
        if (stroke != null)
        {
            if (GUIUtility.hotControl != capture || e.type == EventType.Ignore ||
                (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape))
            {
                if (e.type == EventType.KeyDown) e.Use();
                Cancel();
                return;
            }
            if (e.type != EventType.MouseDrag && e.rawType != EventType.MouseUp) return;
            if (inside) stroke.Extend(cell);
            if (e.rawType == EventType.MouseUp)
            {
                if (stroke.Cells.Count >= 2)
                {
                    var path = new ArrowLevel.Path { cells = new List<Vector2Int>(stroke.Cells).ToArray() };
                    Change("Draw arrow", () => ArrayUtility.Add(ref level.arrows, path));
                }
                Cancel();
            }
            e.Use();
            Repaint();
            return;
        }
        if (!inside || e.type != EventType.MouseDown || e.button > 1 || GUIUtility.hotControl != 0) return;
        GUI.FocusControl(null);
        int wall = Array.IndexOf(level.walls, cell);
        int arrow = Array.FindIndex(level.arrows, path => Array.IndexOf(path.cells, cell) >= 0);
        if (e.button == 1 || mode == 2)
        {
            if (arrow >= 0) Change("Erase arrow", () => ArrayUtility.RemoveAt(ref level.arrows, arrow));
            else if (wall >= 0) Change("Erase wall", () => ArrayUtility.RemoveAt(ref level.walls, wall));
        }
        else if (arrow < 0 && wall < 0)
        {
            if (mode == 1) Change("Place wall", () => ArrayUtility.Add(ref level.walls, cell));
            else
            {
                var occupied = new HashSet<Vector2Int>(level.walls);
                foreach (var path in level.arrows) occupied.UnionWith(path.cells);
                stroke = new GridStroke(cell, occupied);
                GUIUtility.hotControl = capture = id;
            }
        }
        e.Use();
        Repaint();
    }

    void Change(string label, Action edit)
    {
        Undo.RecordObject(Level, label);
        edit();
        EditorUtility.SetDirty(Level);
        AssetDatabase.SaveAssetIfDirty(Level);
    }

    void Paint(Rect board, float size)
    {
        GUI.BeginClip(board);
        var bounds = new Rect(Vector2.zero, board.size);
        EditorGUI.DrawRect(bounds, new Color(.95f, .97f, .99f));
        var grid = new Color(.81f, .86f, .9f);
        for (int x = 0; x <= Level.width; x++) EditorGUI.DrawRect(new Rect(x * size, 0, 1, board.height), grid);
        for (int y = 0; y <= Level.height; y++) EditorGUI.DrawRect(new Rect(0, y * size, board.width, 1), grid);
        foreach (var wall in Level.walls)
            EditorGUI.DrawRect(new Rect((Vector2)wall * size + Vector2.one * (.15f * size), Vector2.one * (.7f * size)), Color.gray);
        var old = Handles.color;
        foreach (var path in Level.arrows) DrawPath(path.cells, size, Ink);
        if (stroke != null) DrawPath(stroke.Cells, size, Teal);
        Handles.color = old;
        GUI.EndClip();
    }

    static void DrawPath(IReadOnlyList<Vector2Int> cells, float size, Color color)
    {
        if (cells.Count == 0) return;
        var points = new Vector3[cells.Count];
        for (int i = 0; i < cells.Count; i++)
            points[i] = ((Vector2)cells[i] + Vector2.one * .5f) * size;
        Handles.color = color;
        Handles.DrawSolidDisc(points[0], Vector3.forward, size * .09f);
        if (points.Length == 1) return;
        float width = Mathf.Max(2, size * .19f);
        Handles.DrawAAPolyLine(width, points);
        var tip = points[points.Length - 1];
        var dir = (tip - points[points.Length - 2]).normalized;
        var side = Vector3.Cross(Vector3.forward, dir) * (.26f * size);
        var back = tip - dir * (.31f * size);
        Handles.DrawAAPolyLine(width, back + side, tip, back - side);
    }
}
