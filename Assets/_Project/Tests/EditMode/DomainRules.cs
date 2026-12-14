using System.Linq;
using ChibiRealms.Domain;
using NUnit.Framework;

namespace ChibiRealms.Tests
{
// Mirrors the six backend rule cases so offline play and the authoritative server agree.
public class DomainRules
{
    [Test]
    public void TC_FEAT_002_US1_01_ChessAcceptsLegalOpeningMove()
    {
        var board = new Board(false);
        Assert.IsTrue(board.Play(new Move { from = new Square(4, 1), to = new Square(4, 3) }));
        Assert.IsNull(board.Outcome);
        Assert.IsFalse(board.First);
        Assert.AreEqual('.', board.At(4, 1));
        Assert.AreEqual('P', board.At(4, 3));
    }

    [Test]
    public void TC_FEAT_002_US1_02_ChessRejectsIllegalMoveWithoutMutatingState()
    {
        var board = new Board(false);
        Assert.IsFalse(board.Play(new Move { from = new Square(4, 0), to = new Square(4, 2) }));
        Assert.IsNull(board.Outcome);
        Assert.IsTrue(board.First);
        Assert.AreEqual('K', board.At(4, 0));
        Assert.AreEqual('.', board.At(4, 2));
    }

    [Test]
    public void TC_FEAT_002_US1_03_ChessPromotesAPawnToKnight()
    {
        var board = new Board(false);
        // The a-pawn runs up its file, takes the b7 pawn and promotes with a capture,
        // while the g8 knight shuffles so Black never disturbs the route.
        var path = new[]
        {
            new Move { from = new Square(0, 1), to = new Square(0, 2) },
            new Move { from = new Square(6, 7), to = new Square(5, 5) },
            new Move { from = new Square(0, 2), to = new Square(0, 3) },
            new Move { from = new Square(5, 5), to = new Square(6, 7) },
            new Move { from = new Square(0, 3), to = new Square(0, 4) },
            new Move { from = new Square(6, 7), to = new Square(5, 5) },
            new Move { from = new Square(0, 4), to = new Square(0, 5) },
            new Move { from = new Square(5, 5), to = new Square(6, 7) },
            new Move { from = new Square(0, 5), to = new Square(1, 6) },
            new Move { from = new Square(6, 7), to = new Square(5, 5) },
        };
        for (int i = 0; i < path.Length; i++)
            Assert.IsTrue(board.Play(path[i]), "step " + i);
        var promote = new Move { from = new Square(1, 6), to = new Square(2, 7), promotion = "knight" };
        Assert.IsTrue(board.Play(promote));
        Assert.AreEqual('N', board.At(2, 7));
        Assert.IsNull(board.Outcome);
        Assert.IsFalse(board.First);
    }

    [Test]
    public void TC_FEAT_002_US2_01_XiangqiOpeningMatchesServerLegalMoveCount()
    {
        var board = new Board(true);
        Assert.IsTrue(board.Eastern);
        Assert.AreEqual('K', board.At(4, 0));
        Assert.AreEqual('C', board.At(1, 2));
        Assert.AreEqual('S', board.At(0, 3));
        Assert.AreEqual(44, board.Moves().Count());
    }

    [Test]
    public void TC_FEAT_002_US2_02_XiangqiRejectsHorseMoveBlockedByItsLeg()
    {
        var board = new Board(true);
        Assert.IsFalse(board.Play(new Move { from = new Square(1, 0), to = new Square(3, 1) }));
        Assert.IsNull(board.Outcome);
        Assert.IsTrue(board.First);
        Assert.AreEqual('H', board.At(1, 0));
        Assert.AreEqual('.', board.At(3, 1));
    }

    [Test]
    public void TC_FEAT_002_US2_03_XiangqiOpeningHorseMoveIsLegalAndSwitchesTurn()
    {
        var board = new Board(true);
        Assert.IsTrue(board.Play(new Move { from = new Square(1, 0), to = new Square(0, 2) }));
        Assert.IsNull(board.Outcome);
        Assert.IsFalse(board.First);
        Assert.AreEqual('H', board.At(0, 2));
    }
}
}
