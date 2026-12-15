using System.Collections.Generic;
using UnityEngine;

namespace MazeOut.EditorTools
{
    // Fill gaps between mouse events by crossing one grid boundary at a time.
    internal sealed class GridStroke
    {
        readonly HashSet<Vector2Int> occupied;
        readonly List<Vector2Int> cells = new List<Vector2Int>();
        public IReadOnlyList<Vector2Int> Cells => cells;

        public GridStroke(Vector2Int start, HashSet<Vector2Int> occupied)
        {
            this.occupied = occupied;
            cells.Add(start);
        }

        public void Extend(Vector2Int target)
        {
            var current = cells[cells.Count - 1];
            var delta = target - current;
            int dx = System.Math.Abs(delta.x), dy = System.Math.Abs(delta.y);
            int x = 0, y = 0;
            while (x < dx || y < dy)
            {
                if ((2L * x + 1) * dy <= (2L * y + 1) * dx)
                {
                    current.x += System.Math.Sign(delta.x);
                    x++;
                }
                else
                {
                    current.y += System.Math.Sign(delta.y);
                    y++;
                }
                if (cells.Count > 1 && current == cells[cells.Count - 2])
                    cells.RemoveAt(cells.Count - 1);
                else if (occupied.Contains(current) || cells.Contains(current))
                    break;
                else
                    cells.Add(current);
            }
        }
    }
}
