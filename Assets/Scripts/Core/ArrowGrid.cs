using System;
using System.Collections.Generic;
using UnityEngine;

namespace MazeOut
{
    public sealed class ArrowGrid
    {
        public sealed class Piece
        {
            // Ordered from tail to head, one entry per occupied cell.
            public IReadOnlyList<Vector2Int> Cells { get; }
            public Vector2Int Head => Cells[Cells.Count - 1];
            public Vector2Int Direction => Head - Cells[Cells.Count - 2];

            internal Piece(Vector2Int[] cells)
            {
                Cells = Array.AsReadOnly((Vector2Int[])cells.Clone());
            }

            // Sample the original path, extending it straight past the head.
            public Vector2 Point(float index)
            {
                int i = (int)index;
                if (i >= Cells.Count - 1)
                    return (Vector2)Head + (Vector2)Direction * (index - (Cells.Count - 1));
                return Vector2.Lerp(Cells[i], Cells[i + 1], index - i);
            }
        }

        public readonly int Width, Height;
        readonly Dictionary<Vector2Int, Piece> occupied = new Dictionary<Vector2Int, Piece>();
        readonly HashSet<Vector2Int> walls = new HashSet<Vector2Int>();
        readonly List<Piece> pieces = new List<Piece>();
        public IReadOnlyList<Piece> Pieces => pieces;
        public IEnumerable<Vector2Int> Walls => walls;

        public ArrowGrid(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Invalid grid dimensions");
            Width = width;
            Height = height;
        }

        bool Inside(Vector2Int p) => p.x >= 0 && p.x < Width && p.y >= 0 && p.y < Height;
        public Piece At(Vector2Int p) => occupied.TryGetValue(p, out var piece) ? piece : null;
        bool Blocked(Vector2Int p) => walls.Contains(p) || occupied.ContainsKey(p);

        public void AddWall(Vector2Int cell)
        {
            if (!Inside(cell) || Blocked(cell)) throw new ArgumentException("Invalid wall position");
            walls.Add(cell);
        }

        public Piece Spawn(params Vector2Int[] cells)
        {
            if (cells.Length < 2) throw new ArgumentException("An arrow needs a tail and head");
            var seen = new HashSet<Vector2Int>();
            for (int i = 0; i < cells.Length; i++)
            {
                var cell = cells[i];
                if (!Inside(cell) || Blocked(cell) || !seen.Add(cell))
                    throw new ArgumentException("Invalid or occupied arrow cell");
                if (i > 0 && (cell - cells[i - 1]).sqrMagnitude != 1)
                    throw new ArgumentException("Arrow cells must be cardinal neighbors");
            }
            var piece = new Piece(cells);
            foreach (var cell in cells) occupied.Add(cell, piece);
            pieces.Add(piece);
            return piece;
        }

        public bool CanEscape(Piece piece)
        {
            if (piece == null || At(piece.Head) != piece) return false;
            for (var p = piece.Head + piece.Direction; Inside(p); p += piece.Direction)
                if (Blocked(p)) return false;
            return true;
        }

        public bool TryEscape(Piece piece)
        {
            if (!CanEscape(piece)) return false;
            pieces.Remove(piece);
            foreach (var cell in piece.Cells) occupied.Remove(cell);
            return true;
        }
    }
}
