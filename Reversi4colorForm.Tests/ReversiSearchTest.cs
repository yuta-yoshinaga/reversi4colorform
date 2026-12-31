using System;
using System.Linq;
using Reversi4colorForm;
using Xunit;

namespace Reversi4colorForm.Tests
{
	/// <summary>
	/// The CPU that plays random games to the end. The position has two empty squares, so every
	/// random game from it is the same and the best move does not depend on the seed.
	/// </summary>
	public class ReversiSearchTest
	{
		private const int Size = 6;
		// Black loses with square 5, because red then takes square 12, and wins with square 12.
		// If red never moved, both squares would be worth the same.
		private const string Position = "144140" + "212222" + "024311" + "121114" + "441434" + "141433";

		private static int[] Stones(int turn)
		{
			return Position.Select(c => c == '0' ? 0 : (c - '1' + turn) % 4 + 1).ToArray();
		}

		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void ItFindsTheOnlyWinningMoveForEveryColor(int turn)
		{
			for (var seed = 0; seed < 10; seed++)
			{
				Assert.Equal(12, new ReversiSearch(Stones(turn), Size, new Random(seed)).best(new[] { 5, 12 }, turn + 1, 500));
				Assert.Equal(12, new ReversiSearch(Stones(turn), Size, new Random(seed)).best(new[] { 12, 5 }, turn + 1, 500));
			}
		}

		[Fact]
		public void TheOnlyMoveIsTakenAndTheInputIsNotChanged()
		{
			var stones = Stones(0);
			var search = new ReversiSearch(stones, Size, new Random(1));

			Assert.Equal(5, search.best(new[] { 5 }, 1, 500));
			Assert.Equal(12, search.best(new[] { 5, 12 }, 1, 500));
			Assert.Equal(12, search.best(new[] { 5, 12 }, 1, 500)); // each game starts from the same board
			Assert.Equal(Stones(0), stones);
		}

		[Fact]
		public void EveryMoveIsTriedEvenWithoutABudget()
		{
			Assert.Equal(12, new ReversiSearch(Stones(0), Size, new Random(1)).best(new[] { 5, 12 }, 1, 0));
		}

		[Fact]
		public void AStrongerCpuTriesMore()
		{
			Assert.True(ReversiSearch.budget(ReversiConst.DEF_TYPE_FAIR) > 0);
			Assert.True(ReversiSearch.budget(ReversiConst.DEF_TYPE_HARD) >= ReversiSearch.budget(ReversiConst.DEF_TYPE_FAIR) * 4);
		}

		[Theory]
		[InlineData(ReversiConst.DEF_TYPE_FAIR, 1)]
		[InlineData(ReversiConst.DEF_TYPE_FAIR, 3)]
		[InlineData(ReversiConst.DEF_TYPE_HARD, 4)]
		public void AWholeGameIsPlayedToTheEnd(int type, int player)
		{
			var play = new ReversiPlay();
			play.mSetting.mMode = ReversiConst.DEF_MODE_ONE;
			play.mSetting.mType = type;
			play.mSetting.mPlayer = player;
			play.mSetting.mMasuCnt = 6;
			play.mSetting.mGameSpd = ReversiConst.DEF_GAME_SPD_FAST;
			play.mSetting.mEndAnim = ReversiConst.DEF_END_ANIM_OFF;
			play.reset();
			for (var i = 0; i < 40 && play.mGameEndSts == 0; i++)
			{
				Assert.Equal(0, play.mReversi.getColorEna(player));
				var point = play.mReversi.getPoint(player, 0);
				play.reversiPlay(point.y, point.x);
			}

			Assert.Equal(1, play.mGameEndSts);
			Assert.NotEqual(0, play.mReversi.getGameEndSts());
		}
	}
}
