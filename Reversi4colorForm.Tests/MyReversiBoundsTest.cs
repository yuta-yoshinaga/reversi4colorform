using Reversi4colorForm;
using Xunit;

namespace Reversi4colorForm.Tests
{
	/// <summary>
	/// The squares just outside the board are refused, both inside the arrays (a small
	/// board) and at their end (the largest board).
	/// </summary>
	public class MyReversiBoundsTest
	{
		private const int Max = ReversiConst.DEF_MASU_CNT_MAX_VAL;

		private static MyReversi Board(int size)
		{
			var reversi = new MyReversi(Max, Max);
			Assert.Equal(0, reversi.setMasuCnt(size));
			return reversi;
		}

		public static TheoryData<int, int, int> Outside()
		{
			var data = new TheoryData<int, int, int>();
			foreach (var size in new[] { 6, Max })
			{
				data.Add(size, size, 0);
				data.Add(size, 0, size);
				data.Add(size, -1, 0);
				data.Add(size, 0, -1);
			}
			return data;
		}

		[Theory]
		[MemberData(nameof(Outside))]
		public void SquaresOutsideTheBoardAreRefused(int size, int y, int x)
		{
			var reversi = Board(size);

			Assert.Equal(-1, reversi.getMasuSts(y, x));
			Assert.Equal(-1, reversi.getMasuStsOld(y, x));
			for (var color = ReversiConst.REVERSI_STS_BLACK; color <= ReversiConst.REVERSI_STS_RED; color++)
			{
				Assert.Equal(0, reversi.getMasuStsEna(color, y, x));
				Assert.Equal(-1, reversi.getMasuStsCnt(color, y, x));
				Assert.Equal(0, reversi.getPassEna(color, y, x));
				Assert.Null(reversi.getPointAnz(color, y, x));
				Assert.Equal(-1, reversi.setMasuSts(color, y, x));
			}
		}

		[Fact]
		public void ShrinkingTheBoardLeavesNoMoveOutsideIt()
		{
			var reversi = Board(10);
			// Black can take white at row 5 by a move at row 6, which a 6x6 board does not have.
			for (var y = 0; y < 10; y++)
			{
				for (var x = 0; x < 10; x++) reversi.setMasuStsForcibly(ReversiConst.REVERSI_STS_NONE, y, x);
			}
			reversi.setMasuStsForcibly(ReversiConst.REVERSI_STS_BLACK, 4, 0);
			reversi.setMasuStsForcibly(ReversiConst.REVERSI_STS_WHITE, 5, 0);
			reversi.AnalysisReversi(0, 0, 0, 0);
			Assert.NotEqual(0, reversi.getMasuStsEna(ReversiConst.REVERSI_STS_BLACK, 6, 0));

			Assert.Equal(0, reversi.setMasuCnt(6));

			Assert.Equal(0, reversi.getMasuStsEna(ReversiConst.REVERSI_STS_BLACK, 6, 0));
			Assert.Equal(-1, reversi.setMasuSts(ReversiConst.REVERSI_STS_BLACK, 6, 0));
		}

		[Theory]
		[InlineData(6)]
		[InlineData(Max)]
		public void TheLastSquareAndIndexStayInside(int size)
		{
			var reversi = Board(size);
			var last = size - 1;

			Assert.Equal(0, reversi.setMasuStsForcibly(ReversiConst.REVERSI_STS_RED, last, last));
			Assert.Equal(ReversiConst.REVERSI_STS_RED, reversi.getMasuSts(last, last));
			Assert.NotNull(reversi.getPointAnz(ReversiConst.REVERSI_STS_RED, last, last));
			Assert.NotNull(reversi.getPoint(ReversiConst.REVERSI_STS_RED, size * size - 1));
			Assert.NotNull(reversi.getHistory(size * size - 1));
			Assert.Null(reversi.getPoint(ReversiConst.REVERSI_STS_RED, size * size));
			Assert.Null(reversi.getHistory(size * size));
		}
	}
}
