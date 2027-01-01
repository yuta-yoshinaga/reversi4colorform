using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Reversi4colorForm;
using Xunit;

namespace Reversi4colorForm.Tests
{
	/// <summary>
	/// The opening moves, taking a move back, the record of the moves and the mark of the last one.
	/// Random moves are never compared with fixed squares, only with a state read before.
	/// </summary>
	public class ReversiPlayUndoTest
	{
		private const int AgainstCpu = ReversiConst.DEF_MODE_ONE;
		private const int FourPlayers = ReversiConst.DEF_MODE_TWO;

		private static ReversiPlay Game(int mode, int player = 1, int type = ReversiConst.DEF_TYPE_EASY, int size = 12)
		{
			var play = new ReversiPlay();
			play.mSetting.mMode = mode;
			play.mSetting.mPlayer = player;
			play.mSetting.mType = type;
			play.mSetting.mMasuCnt = size;
			play.mSetting.mGameSpd = ReversiConst.DEF_GAME_SPD_FAST;
			play.mSetting.mEndAnim = ReversiConst.DEF_END_ANIM_OFF;
			play.reset();
			return play;
		}

		private static string Board(ReversiPlay play)
		{
			var size = play.mSetting.mMasuCnt;
			return string.Concat(from y in Enumerable.Range(0, size) from x in Enumerable.Range(0, size) select play.mReversi.getMasuSts(y, x).ToString());
		}

		private static (int color, int y, int x)[] History(ReversiPlay play)
		{
			return Enumerable.Range(0, play.mReversi.getHistoryCnt()).Select(i => play.mReversi.getHistory(i)).Select(h => (h.color, h.point.y, h.point.x)).ToArray();
		}

		private static ReversiPoint PlayFirstLegal(ReversiPlay play)
		{
			var point = play.mReversi.getPoint(play.mCurColor, 0);
			var move = new ReversiPoint { y = point.y, x = point.x };
			play.reversiPlay(move.y, move.x);
			return move;
		}

		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		public void TheCpusBeforeTheHumanMoveFirst(int player)
		{
			for (var i = 0; i < 20; i++)
			{
				var play = Game(AgainstCpu, player, size: 6);
				var colors = History(play).Select(h => h.color).ToArray();

				Assert.Equal(player > 1, colors.Contains(ReversiConst.REVERSI_STS_BLACK));
				Assert.Equal(colors.Distinct().OrderBy(c => c), colors);
				Assert.All(colors, color => Assert.True(color < player));
				Assert.Equal(player, play.mCurColor);
				Assert.Equal(0, play.mReversi.getColorEna(player));
			}
		}

		[Fact]
		public void UndoTakesBackOneMoveOfFourPlayers()
		{
			var play = Game(FourPlayers);
			PlayFirstLegal(play);
			PlayFirstLegal(play);
			var board = Board(play);
			var history = History(play);
			var color = play.mCurColor;
			PlayFirstLegal(play);
			Assert.NotEqual(board, Board(play));

			play.undo();

			Assert.Equal(board, Board(play));
			Assert.Equal(history, History(play));
			Assert.Equal(color, play.mCurColor);
			Assert.Equal(0, play.mReversi.getColorEna(color));
			Assert.Equal(1, play.mUndone);
			Assert.Equal(0, play.mPlayLock);
		}

		[Theory]
		[InlineData(1)]
		[InlineData(3)]
		[InlineData(4)]
		public void UndoAgainstCpusGoesBackToTheLastTurnOfTheHuman(int player)
		{
			var play = Game(AgainstCpu, player);
			var board = Board(play);
			var opening = History(play);
			PlayFirstLegal(play);
			Assert.True(play.mReversi.getHistoryCnt() > opening.Length);

			play.undo();

			Assert.Equal(board, Board(play));
			Assert.Equal(opening, History(play));
			Assert.Equal(player, play.mCurColor);
			Assert.Equal(1, play.mUndone);
		}

		[Fact]
		public void TheBoardStaysPlayableAfterUndo()
		{
			var play = Game(FourPlayers);
			PlayFirstLegal(play);
			play.undo();

			var move = PlayFirstLegal(play);

			Assert.Equal(new[] { (ReversiConst.REVERSI_STS_BLACK, move.y, move.x) }, History(play));
		}

		[Theory]
		[InlineData(FourPlayers, 1)]
		[InlineData(AgainstCpu, 3)] // only the opening moves of the CPUs
		public void UndoWithoutAMoveOfTheHumanDoesNothing(int mode, int player)
		{
			var play = Game(mode, player);
			var board = Board(play);
			var history = History(play);

			Assert.Equal(-1, play.movesToKeep());
			play.undo();

			Assert.Equal(board, Board(play));
			Assert.Equal(history, History(play));
			Assert.Equal(0, play.mUndone);
		}

		[Fact]
		public void UndoIsIgnoredWhileAMoveIsPlayed()
		{
			var play = Game(FourPlayers);
			PlayFirstLegal(play);
			var board = Board(play);
			play.mPlayLock = 1;

			play.undo();

			Assert.Equal(board, Board(play));
			Assert.Equal(1, play.mPlayLock);
		}

		[Fact]
		public void AFinishedGameCannotBeTakenBack()
		{
			var play = Game(FourPlayers);
			PlayFirstLegal(play);
			play.reversiPlayEnd();
			var history = History(play);

			Assert.Equal(-1, play.movesToKeep());
			play.undo();

			Assert.Equal(history, History(play));
			Assert.Equal(0, play.mUndone);
		}

		[Fact]
		public void ResetForgetsThatAMoveWasTakenBack()
		{
			var play = Game(FourPlayers);
			PlayFirstLegal(play);
			play.undo();

			play.reset();

			Assert.Equal(0, play.mUndone);
		}

		[Fact]
		public void TheMovesAreReportedWithColorColumnAndRow()
		{
			var play = Game(FourPlayers);
			var reports = new List<(string text, bool canUndo)>();
			play.moves = (text, canUndo) => reports.Add((text, canUndo));
			play.reset();
			Assert.Equal(("", false), reports.Last());

			var first = PlayFirstLegal(play);
			var second = PlayFirstLegal(play);

			string Name(int color, ReversiPoint p) => color.ToString() + (char)('a' + p.x) + (p.y + 1);
			Assert.Equal((Name(1, first) + " " + Name(2, second), true), reports.Last());
			play.undo();
			Assert.Equal((Name(1, first), true), reports.Last());
			play.undo();
			Assert.Equal(("", false), reports.Last());
		}

		[Fact]
		public void TheMarkIsGoneBeforeTheEndAnimation()
		{
			var play = Game(FourPlayers);
			play.mSetting.mEndAnim = ReversiConst.DEF_END_ANIM_ON;
			play.mSetting.mEndDrawInterVal = 0;
			play.mSetting.mEndInterVal = 0;
			PlayFirstLegal(play);
			var mark = (y: 0, x: 0);
			var marksWhileDrawing = new List<(int y, int x)>();
			play.lastMove = (y, x) => mark = (y, x);
			play.drawSingle = (y, x, sts, bk, text) => marksWhileDrawing.Add(mark);

			play.reversiPlayEnd();

			Assert.NotEmpty(marksWhileDrawing);
			Assert.All(marksWhileDrawing, m => Assert.Equal((-1, -1), m));
		}

		[Fact]
		public void TheLastMoveIsReported()
		{
			var play = Game(FourPlayers);
			var marks = new List<(int y, int x)>();
			play.lastMove = (y, x) => marks.Add((y, x));
			play.reset();
			Assert.Equal((-1, -1), marks.Last());

			var first = PlayFirstLegal(play);
			Assert.Equal((first.y, first.x), marks.Last());
			var second = PlayFirstLegal(play);
			Assert.Equal((second.y, second.x), marks.Last());
			play.undo();
			Assert.Equal((first.y, first.x), marks.Last());
			play.drawUpdateForcibly(ReversiConst.DEF_ASSIST_OFF);
			Assert.Equal((first.y, first.x), marks.Last());
		}

		[Fact]
		public void AResetDuringTheTurnOfTheCpusStopsThem()
		{
			var play = Game(AgainstCpu);
			Thread reset = null;
			play.drawSingle = (y, x, sts, bk, text) =>
			{
				if (reset != null) return;
				reset = new Thread(play.reset);
				reset.Start();
				Assert.True(SpinWait.SpinUntil(() => play.mResetPending != 0, 5000));
			};

			PlayFirstLegal(play);

			Assert.True(reset.Join(5000));
			Assert.Equal(0, play.mReversi.getHistoryCnt());
			Assert.Equal(16, Board(play).Count(c => c != '0'));
			Assert.Equal(0, play.mPlayLock);
			Assert.Equal(0, play.mResetPending);
			PlayFirstLegal(play);
			Assert.True(play.mReversi.getHistoryCnt() > 0);
		}
	}
}
