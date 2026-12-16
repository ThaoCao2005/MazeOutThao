using UnityEngine;
using UnityEngine.UI;

namespace MazeOut
{
    public sealed class PlayerLives : MaskableGraphic
    {
        public const int Maximum = 3;
        public int Remaining { get; private set; } = Maximum;
        public bool Empty => Remaining == 0;
        public Color emptyColor = new Color(.7f, .76f, .81f);

        public void ResetLives()
        {
            Remaining = Maximum;
            SetVerticesDirty();
        }

        public void LoseLife()
        {
            if (Empty) return;
            Remaining--;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float slot = rect.width / Maximum;
            float scale = Mathf.Min(slot * .8f, rect.height) / 32f;
            const int steps = 48;
            for (int i = 0; i < Maximum; i++)
            {
                Color32 tint = i < Remaining ? color : emptyColor;
                var center = new Vector2(rect.xMin + (i + .5f) * slot, rect.center.y);
                int start = mesh.currentVertCount;
                mesh.AddVert(center, tint, Vector2.zero);
                // Sample a heart outline clockwise around its center.
                for (int j = 0; j < steps; j++)
                {
                    float t = 2 * Mathf.PI * j / steps;
                    float s = Mathf.Sin(t);
                    float x = 16 * s * s * s;
                    float y = 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2*t) -
                              2 * Mathf.Cos(3*t) - Mathf.Cos(4*t) + 2.5f;
                    mesh.AddVert(center + new Vector2(x, y) * scale, tint, Vector2.zero);
                }
                for (int j = 0; j < steps; j++)
                    mesh.AddTriangle(start, start + 1 + j, start + 1 + (j + 1) % steps);
            }
        }
    }
}
