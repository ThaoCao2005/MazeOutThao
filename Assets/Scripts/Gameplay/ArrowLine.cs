using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MazeOut
{
    // A continuous line in Canvas coordinates, clipped by the board's RectMask2D.
    public sealed class ArrowLine : MaskableGraphic
    {
        [Min(1)] public float thickness = 15;
        [SerializeField, HideInInspector] List<Vector2> points = new List<Vector2>();

        public void Trace(ArrowGrid.Piece piece, float distance, Vector2 tip)
        {
            points.Clear();
            points.Add(ArrowGame.Position(piece.Point(distance)));
            for (int i = (int)distance + 1; i < piece.Cells.Count - 1; i++)
            {
                var cells = piece.Cells;
                if (cells[i] - cells[i - 1] != cells[i + 1] - cells[i])
                    points.Add(ArrowGame.Position(cells[i]));
            }
            points.Add(tip);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (points.Count < 2) return;
            var incoming = (points[1] - points[0]).normalized;
            for (int i = 0; i < points.Count; i++)
            {
                var outgoing = i + 1 < points.Count ? (points[i + 1] - points[i]).normalized : incoming;
                // Share the two edge vertices across each right-angle join.
                var side = Vector2.Perpendicular(incoming + outgoing) *
                    (thickness * .5f / (1f + Vector2.Dot(incoming, outgoing)));
                mesh.AddVert(points[i] + side, color, Vector2.zero);
                mesh.AddVert(points[i] - side, color, Vector2.zero);
                int j = 2 * i;
                if (j > 0)
                {
                    mesh.AddTriangle(j - 2, j, j - 1);
                    mesh.AddTriangle(j - 1, j, j + 1);
                }
                incoming = outgoing;
            }
        }
    }
}
