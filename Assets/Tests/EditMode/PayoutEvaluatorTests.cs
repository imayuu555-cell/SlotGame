using NUnit.Framework;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Tests.EditMode
{
    public class PayoutEvaluatorTests
    {
        private PayoutTable _table;
        private PayoutEvaluator _evaluator;

        [SetUp]
        public void SetUp()
        {
            _table = ScriptableObject.CreateInstance<PayoutTable>();
            _evaluator = new PayoutEvaluator();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_table);
        }

        [Test]
        public void Evaluate_MatchesFiveConsecutiveNormalSymbols()
        {
            SymbolType[,] grid = FilledGrid(SymbolType.Cherry);

            var hits = _evaluator.Evaluate(grid, CreateContext(10));

            Assert.That(hits.Count, Is.EqualTo(3));
            Assert.That(hits[0].count, Is.EqualTo(5));
            Assert.That(hits[0].payoutCoins, Is.EqualTo(80));
        }

        [Test]
        public void Evaluate_MatchesFourInTheMiddleWithoutAddingThreeHit()
        {
            SymbolType[,] grid = FilledGrid(SymbolType.Wild);
            grid[1, 0] = SymbolType.Star;
            grid[1, 1] = SymbolType.Lemon;
            grid[1, 2] = SymbolType.Lemon;
            grid[1, 3] = SymbolType.Lemon;
            grid[1, 4] = SymbolType.Lemon;

            var hits = _evaluator.Evaluate(grid, CreateContext(10));

            Assert.That(hits.Count, Is.EqualTo(1));
            Assert.That(hits[0].rowIndex, Is.EqualTo(1));
            Assert.That(hits[0].startCol, Is.EqualTo(1));
            Assert.That(hits[0].count, Is.EqualTo(4));
        }

        [Test]
        public void Evaluate_MatchesThreeStartingAtSecondColumn()
        {
            SymbolType[,] grid = FilledGrid(SymbolType.Bar);
            grid[1, 1] = SymbolType.Lemon;
            grid[1, 2] = SymbolType.Lemon;
            grid[1, 3] = SymbolType.Lemon;

            var hits = _evaluator.Evaluate(grid, CreateContext(10));

            Assert.That(hits.Exists(hit => hit.rowIndex == 1
                && hit.startCol == 1
                && hit.count == 3), Is.True);
            Assert.That(hits.FindAll(hit => hit.rowIndex == 1).Count, Is.EqualTo(1));
        }

        [Test]
        public void Evaluate_WildOnlyMatchIsNotAWin()
        {
            SymbolType[,] grid = FilledGrid(SymbolType.Wild);

            var hits = _evaluator.Evaluate(grid, CreateContext(10));

            Assert.That(hits.Count, Is.Zero);
        }

        [Test]
        public void Evaluate_StarScatterUsesTotalBoardCountAndAwardsFiveFreeSpins()
        {
            SymbolType[,] grid = FilledGrid(SymbolType.Lemon);
            grid[0, 0] = SymbolType.Star;
            grid[1, 2] = SymbolType.Star;
            grid[2, 4] = SymbolType.Star;
            grid[0, 4] = SymbolType.Star;
            grid[1, 4] = SymbolType.Star;

            var hits = _evaluator.Evaluate(grid, CreateContext(10));
            var starHit = hits.Find(hit => hit.kind == WinKind.StarScatter);

            Assert.That(starHit.kind, Is.EqualTo(WinKind.StarScatter));
            Assert.That(starHit.count, Is.EqualTo(5));
            Assert.That(starHit.freeSpinsAwarded, Is.EqualTo(5));
        }

        [Test]
        public void Evaluate_DoesNotAwardFreeSpinsDuringFreeSpin()
        {
            SymbolType[,] grid = FilledGrid(SymbolType.Lemon);
            grid[0, 0] = SymbolType.Star;
            grid[1, 2] = SymbolType.Star;
            grid[2, 4] = SymbolType.Star;
            PayoutEvaluationContext context = CreateContext(10);
            context.isFreeSpin = true;

            var starHit = _evaluator.Evaluate(grid, context).Find(hit => hit.kind == WinKind.StarScatter);

            Assert.That(starHit.freeSpinsAwarded, Is.Zero);
        }

        [Test]
        public void Evaluate_ModifiersChangeMultiplierAndPayout()
        {
            SymbolType[,] grid = FilledGrid(SymbolType.Bar);
            PayoutEvaluationContext context = CreateContext(10);
            context.multiplierModifier = (symbol, count, baseMultiplier) => baseMultiplier * 2;
            context.payoutModifier = (hit, payout) => payout + 7;

            var hit = _evaluator.Evaluate(grid, context)[0];

            Assert.That(hit.finalMultiplier, Is.EqualTo(80));
            Assert.That(hit.payoutCoins, Is.EqualTo(807));
        }

        [Test]
        public void CalculateTotalPayout_SumsHorizontalAndScatterHits()
        {
            SymbolType[,] grid = FilledGrid(SymbolType.Lemon);
            grid[2, 0] = SymbolType.Star;
            grid[2, 2] = SymbolType.Star;
            grid[2, 4] = SymbolType.Star;

            long total = _evaluator.CalculateTotalPayout(grid, CreateContext(10));

            Assert.That(total, Is.EqualTo(250));
        }

        private PayoutEvaluationContext CreateContext(long bet)
        {
            return new PayoutEvaluationContext
            {
                betCoins = bet,
                payoutTable = _table
            };
        }

        private static SymbolType[,] FilledGrid(SymbolType symbol)
        {
            var grid = new SymbolType[SlotBoard.RowCount, SlotBoard.ReelCount];
            for (int row = 0; row < SlotBoard.RowCount; row++)
            {
                for (int column = 0; column < SlotBoard.ReelCount; column++)
                {
                    grid[row, column] = symbol;
                }
            }

            return grid;
        }
    }
}
