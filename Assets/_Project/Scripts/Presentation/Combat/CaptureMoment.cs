using ChibiRealms.Domain;

namespace ChibiRealms.Presentation.Combat
{
    // Describe a legal move on the pre-move board. Publish only after it is committed.
    public readonly struct CaptureMoment
    {
        public readonly char Attacker, Defender;
        public readonly bool Eastern;
        public readonly Square DefenderSquare;
        public readonly string AttackerCosmeticId, DefenderCosmeticId;
        public CaptureMoment(char attacker, char defender, bool eastern, Square defenderSquare,
            string attackerCosmeticId = null, string defenderCosmeticId = null)
        {
            Attacker = attacker;
            Defender = defender;
            Eastern = eastern;
            DefenderSquare = defenderSquare;
            AttackerCosmeticId = attackerCosmeticId;
            DefenderCosmeticId = defenderCosmeticId;
        }

        public static bool TryDescribe(Board before, Move move, out CaptureMoment moment)
        {
            moment = default;
            if (move.from.file < 0 || move.from.file >= before.Width ||
                move.to.file < 0 || move.to.file >= before.Width ||
                move.from.rank < 0 || move.from.rank >= before.Height ||
                move.to.rank < 0 || move.to.rank >= before.Height) return false;
            char attacker = before.At(move.from.file, move.from.rank);
            char defender = before.At(move.to.file, move.to.rank);
            Square defenderSquare = move.to;
            // A legal diagonal pawn move to an empty square is en passant.
            if (!before.Eastern && char.ToUpperInvariant(attacker) == 'P' &&
                move.from.file != move.to.file && defender == '.')
            {
                defenderSquare = new Square(move.to.file, move.from.rank);
                defender = before.At(defenderSquare.file, defenderSquare.rank);
            }
            if (attacker == '.' || defender == '.' || char.IsUpper(attacker) == char.IsUpper(defender))
                return false;
            moment = new CaptureMoment(attacker, defender, before.Eastern, defenderSquare);
            return true;
        }
    }

    public enum CaptureEffectsMode { Full, Reduced, Off }
}
