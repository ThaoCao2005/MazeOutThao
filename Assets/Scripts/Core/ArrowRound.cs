using System;

namespace MazeOut
{
    public sealed class ArrowRound
    {
        public const int BonusSeconds = 30;
        readonly ArrowGrid grid;
        double deadline;
        public int SecondsLeft { get; private set; }
        public bool TipAvailable { get; private set; } = true;
        public bool BonusAvailable { get; private set; } = true;
        public bool Expired => SecondsLeft == 0;
        public bool Playing => !Expired && grid.Pieces.Count > 0;

        public ArrowRound(ArrowGrid grid, int seconds, double now)
        {
            this.grid = grid;
            SecondsLeft = Math.Max(1, seconds);
            deadline = now + SecondsLeft;
        }

        public void Tick(double now)
        {
            // The final successful click wins immediately, even during its exit animation.
            if (Playing) SecondsLeft = (int)Math.Ceiling(Math.Max(0, deadline - now));
        }

        public bool TryAddTime(double now)
        {
            Tick(now);
            if (!Playing || !BonusAvailable) return false;
            BonusAvailable = false;
            deadline += BonusSeconds;
            SecondsLeft += BonusSeconds;
            return true;
        }

        public ArrowGrid.Piece TakeTip(double now)
        {
            Tick(now);
            if (!Playing || !TipAvailable) return null;
            foreach (var piece in grid.Pieces)
            {
                if (!grid.CanEscape(piece)) continue;
                TipAvailable = false;
                return piece;
            }
            return null;
        }
    }
}
