using UnityEngine;
using UnityEngine.UI;

namespace MazeOut
{
    public sealed class ArrowView : MonoBehaviour
    {
        public RectTransform head;
        public ArrowLine line;
        public Color normalColor = new Color(.08f, .21f, .32f);
        public Color blockedColor = new Color(1, .25f, .13f);
        public Color movingColor = new Color(0, .65f, .52f);

        public void Bind(ArrowGrid.Piece piece, Vector2 boardSize)
        {
            line.rectTransform.sizeDelta = boardSize;
            SetColor(normalColor);
            Draw(piece, 0);
        }

        public void SetColor(Color color)
        {
            line.color = color;
            foreach (var image in head.GetComponentsInChildren<Image>(true)) image.color = color;
        }

        public void Draw(ArrowGrid.Piece piece, float travel)
        {
            Vector2 tip = ArrowGame.Position(piece.Point(travel + piece.Cells.Count - 1));
            var direction = piece.Direction;
            head.anchoredPosition = tip;
            head.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg);
            line.Trace(piece, travel, tip);
        }
    }
}
