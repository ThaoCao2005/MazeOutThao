using System;
using UnityEngine;

namespace MazeOut
{
    [CreateAssetMenu(menuName = "Maze Out/Arrow Level", fileName = "Arrow Level")]
    public sealed class ArrowLevel : ScriptableObject
    {
        [Serializable]
        public class Path
        {
            [Tooltip("Tail to head, one cell per step. The last step sets the exit direction.")]
            public Vector2Int[] cells = { Vector2Int.zero, Vector2Int.right };
        }

        public enum Difficulty { Normal = 0, Hard = 1, SuperHard = 2 }
        public Difficulty difficulty;
        public string DifficultyLabel => difficulty == Difficulty.SuperHard ? "Super Hard" :
            difficulty == Difficulty.Hard ? "Hard" : string.Empty;

        [Min(1)] public int timeLimitSeconds = 120;
        [Header("Top left is (0, 0). Y increases downwards.")]
        [Min(1)] public int width = 8;
        [Min(1)] public int height = 8;
        public Vector2Int[] walls = Array.Empty<Vector2Int>();
        public Path[] arrows = Array.Empty<Path>();

        public ArrowGrid Build()
        {
            var grid = new ArrowGrid(width, height);
            foreach (var wall in walls) grid.AddWall(wall);
            if (arrows.Length == 0) throw new ArgumentException("Add at least one arrow.");
            for (int i = 0; i < arrows.Length; i++)
            {
                try { grid.Spawn(arrows[i].cells); }
                catch (ArgumentException error)
                {
                    throw new ArgumentException($"Arrow {i}: {error.Message}");
                }
            }
            return grid;
        }

        // Every successful click removes exactly one arrow and can only open
        // more paths. Any complete solution therefore attains the lower bound.
        public int ValidateSolution()
        {
            var grid = Build();
            int minimumMoves = grid.Pieces.Count;
            while (grid.Pieces.Count > 0)
            {
                int i = 0;
                while (i < grid.Pieces.Count && !grid.CanEscape(grid.Pieces[i])) i++;
                if (i == grid.Pieces.Count)
                    throw new ArgumentException($"Unsolvable. {i} arrows remain blocked.");
                grid.TryEscape(grid.Pieces[i]);
            }
            return minimumMoves;
        }
    }
}
