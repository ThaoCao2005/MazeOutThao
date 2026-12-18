using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Piece = MazeOut.ArrowGrid.Piece;

namespace MazeOut
{
    public sealed class ArrowGame : MonoBehaviour
    {
        [Tooltip("Edit-mode preview and fallback when Assets/Levels has no numbered levels.")]
        public ArrowLevel level;
        [SerializeField, HideInInspector] ArrowLevel[] sequence = System.Array.Empty<ArrowLevel>();
        int levelIndex;
        bool HasNext => levelIndex + 1 < sequence.Length;

        static int Number(string name)
        {
            var digits = System.Text.RegularExpressions.Regex.Match(name, @"[0-9]+$");
            return int.TryParse(digits.Value, out int number) ? number : -1;
        }

#if UNITY_EDITOR
        // Called on entering Play Mode and on the build's copy of the scene.
        public void CollectLevels()
        {
            var paths = UnityEditor.AssetDatabase.FindAssets("t:ArrowLevel", new[] { "Assets/Levels" });
            var ordered = new SortedDictionary<int, ArrowLevel>();
            System.Array.Sort(paths, System.StringComparer.Ordinal);
            foreach (string guid in paths)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<ArrowLevel>(path);
                if (!asset) continue;
                int number = Number(asset.name);
                if (number < 0) continue;
                if (ordered.ContainsKey(number))
                    Debug.LogWarning($"Duplicate level {number}. Skipping {path}.", asset);
                else ordered.Add(number, asset);
            }
            sequence = new ArrowLevel[ordered.Count];
            ordered.Values.CopyTo(sequence, 0);
        }
#endif
        [Min(1)] public float cellsPerSecond = 15;
        [Header("Scene hierarchy")]
        public RectTransform board, dots, walls, arrows;
        public Text status;
        public Text levelNumber;
        public Text difficultyLabel;
        public Button restart;
        public PlayerLives lives;
        bool Playing => round != null && round.Playing && !lives.Empty;
        [Header("Timer and helpers")]
        public Text timeText, tipsLabel, addTimeLabel;
        public Button tipsButton, addTimeButton;
        public Color tipColor = new Color(.95f, .51f, .03f);
        [Header("Prefabs")]
        public RectTransform dotPrefab, wallPrefab;
        public ArrowView arrowPrefab;

        const float CellSize = 100;
        readonly Dictionary<Piece, ArrowView> views = new Dictionary<Piece, ArrowView>();
        ArrowGrid grid;
        ArrowRound round;
        ArrowView highlighted;
        int displayedSeconds = -1;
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
#if UNITY_EDITOR
            CollectLevels();
#endif
            levelIndex = 0;
            if (sequence.Length > 0) level = sequence[0];
            restart.onClick.AddListener(Restart);
            tipsButton.onClick.AddListener(ShowTip);
            addTimeButton.onClick.AddListener(AddTime);
            Restart();
        }

        void Restart()
        {
            lives.ResetLives();
            Rebuild();
        }

        public void Rebuild()
        {
            if (!level) { status.text = "Assign an Arrow Level"; return; }
            int number = Number(level.name);
            levelNumber.text = number >= 0 ? $"Level {number}" : level.name;
            difficultyLabel.text = level.DifficultyLabel;
            try { grid = level.Build(); }
            catch (System.ArgumentException error)
            {
                status.text = error.Message;
                Debug.LogError(error.Message, level);
                return;
            }
            StopAllCoroutines();
            busy = false;
            highlighted = null;
            round = new ArrowRound(grid, level.timeLimitSeconds, Application.isPlaying ? Time.timeAsDouble : 0);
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
            UpdateClock();
            UpdateHelpers();
            UpdateStatus();
        }

        void UpdateStatus()
        {
            if (round.Expired || lives.Empty) status.text = "Game Over";
            else if (grid.Pieces.Count == 0) status.text = HasNext ? "Level cleared!" : "All levels cleared!";
            else status.text = $"Arrows left   {grid.Pieces.Count}";
        }

        void UpdateClock()
        {
            int seconds = round.SecondsLeft;
            if (displayedSeconds == seconds) return;
            displayedSeconds = seconds;
            timeText.text = $"Time: {seconds / 60}:{seconds % 60:00}";
            if (!round.Expired) return;
            if (highlighted) highlighted.SetColor(highlighted.normalColor);
            UpdateStatus();
            UpdateHelpers();
        }

        void UpdateHelpers()
        {
            tipsButton.interactable = Playing && round.TipAvailable;
            addTimeButton.interactable = Playing && round.BonusAvailable;
            tipsLabel.text = round.TipAvailable ? "Tips (1)" : "Tips (0)";
            addTimeLabel.text = round.BonusAvailable ? "Add Time (1)" : "Add Time (0)";
        }

        public void ShowTip()
        {
            if (!Playing || !round.TipAvailable) return;
            var piece = round.TakeTip(Time.timeAsDouble);
            UpdateClock();
            if (round.Expired) return;
            if (piece == null) { status.text = "No clear path"; return; }
            highlighted = views[piece];
            highlighted.SetColor(tipColor);
            UpdateHelpers();
        }

        public void AddTime()
        {
            if (!Playing) return;
            round.TryAddTime(Time.timeAsDouble);
            UpdateClock();
            UpdateHelpers();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.R)) { Restart(); return; }
            if (!Playing) return;
            round.Tick(Time.timeAsDouble);
            UpdateClock();
            if (round.Expired || busy || !Input.GetMouseButtonDown(0)) return;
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
                lives.LoseLife();
                if (lives.Empty)
                {
                    if (highlighted) highlighted.SetColor(highlighted.normalColor);
                    UpdateStatus();
                    UpdateHelpers();
                }
                view.SetColor(view.blockedColor);
                yield return new WaitForSeconds(.3f);
                view.SetColor(view.normalColor);
            }
            else
            {
                if (highlighted == view) highlighted = null;
                if (!round.Playing) UpdateHelpers();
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
            if (grid.Pieces.Count == 0 && HasNext)
            {
                yield return new WaitForSeconds(.8f);
                level = sequence[++levelIndex];
                Rebuild();
            }
        }
    }
}

