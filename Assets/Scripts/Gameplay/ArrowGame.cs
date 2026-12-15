using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Piece = MazeOut.ArrowGrid.Piece;

namespace MazeOut
{
    public sealed class ArrowGame : MonoBehaviour
    {
        public ArrowLevel level;
        [Min(1)] public float cellsPerSecond = 15;
        [Header("Scene hierarchy")]
        public RectTransform board, dots, walls, arrows;
        public Text status;
        public Button restart;
        [Header("Prefabs")]
        public RectTransform dotPrefab, wallPrefab;
        public ArrowView arrowPrefab;

        const float CellSize = 100;
        readonly Dictionary<Piece, ArrowView> views = new Dictionary<Piece, ArrowView>();
        ArrowGrid grid;
        bool busy;

        public static Vector2 Position(Vector2 cell) =>
            new Vector2(cell.x + .5f, -cell.y - .5f) * CellSize;

        static T SpawnView<T>(T prefab, Transform parent) where T : Component
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                var instance = (T)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
                UnityEditor.Undo.RegisterCreatedObjectUndo(instance.gameObject, "Add board element");
                return instance;
            }
#endif
            return Instantiate(prefab, parent, false);
        }

        static T Slot<T>(Transform parent, int index, T prefab) where T : Component
        {
            var item = index < parent.childCount ? parent.GetChild(index).GetComponent<T>() :
                SpawnView(prefab, parent);
            item.gameObject.SetActive(true);
            return item;
        }

        static void HideUnused(Transform parent, int count)
        {
            for (int i = count; i < parent.childCount; i++)
                parent.GetChild(i).gameObject.SetActive(false);
        }

        void Start()
        {
            restart.onClick.AddListener(Rebuild);
            Rebuild();
        }

        public void Rebuild()
        {
            if (!level) { status.text = "Assign an Arrow Level"; return; }
            try { grid = level.Build(); }
            catch (System.ArgumentException error)
            {
                status.text = error.Message;
                Debug.LogError(error.Message, level);
                return;
            }
            StopAllCoroutines();
            busy = false;
            views.Clear();
            board.sizeDelta = new Vector2(grid.Width, grid.Height) * CellSize;
            board.localScale = Vector3.one * (900f / Mathf.Max(board.sizeDelta.x, board.sizeDelta.y));
            int count = 0;
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    Slot(dots, count++, dotPrefab).anchoredPosition = Position(new Vector2(x, y));
            HideUnused(dots, count);
            count = 0;
            foreach (var cell in grid.Walls)
                Slot(walls, count++, wallPrefab).anchoredPosition = Position(cell);
            HideUnused(walls, count);
            count = 0;
            foreach (var piece in grid.Pieces)
            {
                var view = Slot(arrows, count++, arrowPrefab);
                view.name = $"Arrow {count - 1}";
                view.Bind(piece, board.sizeDelta);
                views.Add(piece, view);
            }
            HideUnused(arrows, count);
            UpdateStatus();
        }

        void UpdateStatus() => status.text = grid.Pieces.Count == 0 ?
            "Board cleared!" : $"Arrows left   {grid.Pieces.Count}";

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.R)) { Rebuild(); return; }
            if (busy || grid == null || !Input.GetMouseButtonDown(0)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(board, Input.mousePosition, null, out var local)) return;
            Vector2 offset = local - new Vector2(board.rect.xMin, board.rect.yMax);
            var cell = Vector2Int.FloorToInt(new Vector2(offset.x, -offset.y) / CellSize);
            var piece = grid.At(cell);
            if (piece != null) StartCoroutine(Move(piece, views[piece]));
        }

        IEnumerator Move(Piece piece, ArrowView view)
        {
            busy = true;
            if (!grid.TryEscape(piece))
            {
                status.text = "Path blocked";
                view.SetColor(view.blockedColor);
                yield return new WaitForSeconds(.3f);
                view.SetColor(view.normalColor);
            }
            else
            {
                view.SetColor(view.movingColor);
                var dir = piece.Direction;
                int steps = dir.x > 0 ? grid.Width - piece.Head.x :
                            dir.x < 0 ? piece.Head.x + 1 :
                            dir.y > 0 ? grid.Height - piece.Head.y : piece.Head.y + 1;
                float end = steps + piece.Cells.Count - 1;
                for (float t = 0; t < end; t += Time.deltaTime * cellsPerSecond)
                {
                    view.Draw(piece, t);
                    yield return null;
                }
                view.gameObject.SetActive(false);
            }
            busy = false;
            UpdateStatus();
        }
    }
}

