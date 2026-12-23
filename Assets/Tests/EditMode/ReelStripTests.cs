using NUnit.Framework;
using SlotGame.Core;
using System.Collections.Generic;

namespace SlotGame.Tests.EditMode
{
    public class ReelStripTests
    {
        [Test]
        public void ReadWindow_WrapsAtEndOfCircularReel()
        {
            var cells = new List<SymbolType>();
            for (int i = 0; i < ReelStrip.Length; i++)
            {
                cells.Add(SymbolType.Cherry);
            }

            cells[48] = SymbolType.Lemon;
            cells[49] = SymbolType.Plum;
            var reel = new ReelStrip(cells);
            var window = new SymbolType[ReelStrip.VisibleRows];

            reel.ReadWindow(48, window);

            Assert.That(window, Is.EqualTo(new[]
            {
                SymbolType.Lemon,
                SymbolType.Plum,
                SymbolType.Cherry
            }));
        }

        [Test]
        public void SlotMachineConfig_CreateReels_Uses50CellsAndConfiguredSpecialCounts()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<SlotMachineConfig>();
            ReelStrip[] reels = config.CreateReels(12345);

            Assert.That(reels.Length, Is.EqualTo(SlotBoard.ReelCount));
            foreach (ReelStrip reel in reels)
            {
                int starCount = 0;
                int wildCount = 0;
                for (int i = 0; i < ReelStrip.Length; i++)
                {
                    SymbolType symbol = reel.GetCellAt(i);
                    Assert.That(ReelStrip.IsNormalSymbol(symbol) || symbol == SymbolType.Star || symbol == SymbolType.Wild);
                    if (symbol == SymbolType.Star) starCount++;
                    if (symbol == SymbolType.Wild) wildCount++;
                }

                Assert.That(starCount + wildCount, Is.InRange(4, 6));
            }

            UnityEngine.Object.DestroyImmediate(config);
        }

        [Test]
        public void ReplaceSymbols_ReplacesExactlyThreeNormalCells()
        {
            var cells = new List<SymbolType>();
            for (int i = 0; i < ReelStrip.Length; i++)
            {
                cells.Add(i < 10 ? SymbolType.Cherry : SymbolType.Lemon);
            }

            var reel = new ReelStrip(cells);
            int changed = reel.ReplaceSymbols(
                SymbolType.Plum,
                3,
                candidate => candidate == SymbolType.Lemon,
                new System.Random(7));

            Assert.That(changed, Is.EqualTo(3));
            int plumCount = 0;
            for (int i = 0; i < ReelStrip.Length; i++)
            {
                if (reel.GetCellAt(i) == SymbolType.Plum) plumCount++;
            }

            Assert.That(plumCount, Is.EqualTo(3));
            Assert.That(reel.GetCellAt(0), Is.EqualTo(SymbolType.Cherry));
        }
    }
}
