using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using Reversi4colorForm;
using Xunit;

namespace Reversi4colorForm.Tests
{
	/// <summary>The result that goes to the record, and a game that goes on after a restart.</summary>
	public class ReversiPlaySaveTest
	{
		private const int AgainstCpu = ReversiConst.DEF_MODE_ONE;
		private const int FourPlayers = ReversiConst.DEF_MODE_TWO;

		private static ReversiPlay New(int mode, int player = 1, int size = 8)
		{
			var play = new ReversiPlay();
			play.mSetting.mMode = mode;
			play.mSetting.mPlayer = player;
			play.mSetting.mType = ReversiConst.DEF_TYPE_EASY;
			play.mSetting.mMasuCnt = size;
			play.mSetting.mGameSpd = ReversiConst.DEF_GAME_SPD_FAST;
			play.mSetting.mEndAnim = ReversiConst.DEF_END_ANIM_OFF;
			return play;
		}

		private static ReversiPlay Game(int mode, int player = 1, int moves = 0)
		{
			// The CPUs move at random and sometimes finish the game this early. Such a game has no save.
			for (var attempt = 0; attempt < 20; attempt++)
			{
				var play = New(mode, player);
				play.reset();
				for (var i = 0; i < moves && play.mGameEndSts == 0; i++) PlayFirstLegal(play);
				if (play.mGameEndSts == 0) return play;
			}
			throw new System.InvalidOperationException("every game was finished early");
		}

		private static void PlayFirstLegal(ReversiPlay play)
		{
			var point = play.mReversi.getPoint(play.mCurColor, 0);
			play.reversiPlay(point.y, point.x);
		}

		private static string Board(ReversiPlay play)
		{
			var size = play.mSetting.mMasuCnt;
			return string.Concat(from y in Enumerable.Range(0, size) from x in Enumerable.Range(0, size) select play.mReversi.getMasuSts(y, x).ToString());
		}

		private static (int winner, int player, int level) End(int mode, int player, bool undone, params int[] counts)
		{
			var play = New(mode, player);
			play.reset();
			for (var y = 0; y < 8; y++) for (var x = 0; x < 8; x++) play.mReversi.setMasuStsForcibly(0, y, x);
			for (var i = 0; i < 4; i++) for (var x = 0; x < counts[i]; x++) play.mReversi.setMasuStsForcibly(i + 1, i * 2, x);
			play.mReversi.AnalysisReversi(0, 0, 0, 0);
			play.mUndone = undone ? 1 : 0;
			var results = new List<(int, int, int)>();
			var message = "";
			play.gameResult = (winner, human, level) => results.Add((winner, human, level));
			play.viewMsgDlg = (title, msg) => message += msg;
			play.reversiPlayEnd();
			play.reversiPlayEnd();
			Assert.Equal(undone && mode == AgainstCpu, message.EndsWith("\n待ったを使ったので、戦績には数えません。"));
			return Assert.Single(results);
		}

		[Fact]
		public void TheResultNamesTheWinnerTheHumanAndTheStrength()
		{
			Assert.Equal((3, 3, 0), End(AgainstCpu, 3, false, 2, 3, 5, 1));
			Assert.Equal((2, 3, 0), End(AgainstCpu, 3, false, 2, 5, 3, 1));
			Assert.Equal((0, 3, 0), End(AgainstCpu, 3, false, 2, 5, 5, 1));
			Assert.NotEqual(0, End(AgainstCpu, 3, false, 5, 5, 2, 1).winner); // a tie of others is a loss
			Assert.NotEqual(3, End(AgainstCpu, 3, false, 5, 5, 2, 1).winner);
		}

		[Fact]
		public void GamesThatDoNotCountHaveNoHuman()
		{
			Assert.Equal(0, End(FourPlayers, 1, false, 5, 3, 2, 1).player);
			Assert.Equal(0, End(AgainstCpu, 1, true, 5, 3, 2, 1).player);
		}

		[Theory]
		[InlineData(FourPlayers, 1, 5)]
		[InlineData(AgainstCpu, 1, 2)]
		[InlineData(AgainstCpu, 3, 0)] // only the opening moves of the CPUs
		[InlineData(AgainstCpu, 4, 2)]
		public void AGameGoesOnFromItsSave(int mode, int player, int moves)
		{
			var play = Game(mode, player, moves);
			play.mUndone = 1;
			var serializer = new XmlSerializer(typeof(ReversiSave));
			var text = new StringWriter();
			serializer.Serialize(text, play.getSave());
			var restored = New(mode, player);
			var reports = new List<string>();
			restored.moves = (record, canUndo) => reports.Add(record);

			Assert.True(restored.restore((ReversiSave)serializer.Deserialize(new StringReader(text.ToString()))));

			Assert.Equal(Board(play), Board(restored));
			Assert.Equal(play.mReversi.getHistoryCnt(), restored.mReversi.getHistoryCnt());
			Assert.Equal(play.mCurColor, restored.mCurColor);
			Assert.Equal(play.movesToKeep(), restored.movesToKeep());
			Assert.Equal(1, restored.mUndone);
			Assert.Equal(0, restored.mPlayLock);
			Assert.Equal(0, restored.mGameEndSts);
			Assert.Equal(play.getSave().mMoves, reports.Last());
			PlayFirstLegal(restored);
			Assert.True(restored.mReversi.getHistoryCnt() > play.mReversi.getHistoryCnt());
		}

		[Fact]
		public void A6By6GameGoesOnFromItsSave()
		{
			var play = New(FourPlayers, size: 6);
			play.reset();
			for (var i = 0; i < 3; i++) PlayFirstLegal(play);
			var serializer = new XmlSerializer(typeof(ReversiSave));
			var text = new StringWriter();
			serializer.Serialize(text, play.getSave());
			var restored = New(FourPlayers, size: 6);

			Assert.True(restored.restore((ReversiSave)serializer.Deserialize(new StringReader(text.ToString()))));
			Assert.Equal(6, restored.mSetting.mMasuCnt);
			Assert.Equal(Board(play), Board(restored));
			Assert.Equal(play.mCurColor, restored.mCurColor);
			PlayFirstLegal(restored);
			Assert.True(restored.mReversi.getHistoryCnt() > play.mReversi.getHistoryCnt());
		}

		[Fact]
		public void AFinishedOrUntouchedGameIsNotSaved()
		{
			Assert.Null(Game(FourPlayers).getSave());
			var play = Game(FourPlayers, moves: 1);
			play.reversiPlayEnd();
			Assert.Null(play.getSave());
		}

		[Fact]
		public void ABrokenSaveIsRefused()
		{
			var good = Game(FourPlayers, moves: 3).getSave();
			var parts = good.mMoves.Split(' ');
			var broken = new[]
			{
				null, "", " ", "x", "1", "1a", "1a0", "1a99", "9a1", "1Z3", "1a1", "1a-1", "1a99999999999",
				parts[1], // white cannot begin
				parts[0] + " " + parts[0],
				parts[0] + "  " + parts[1],
				"2" + parts[0].Substring(1),
				good.mMoves + " 4zz",
			};
			foreach (var moves in broken)
			{
				var play = New(FourPlayers);
				Assert.False(play.restore(new ReversiSave { mMode = good.mMode, mType = good.mType, mPlayer = good.mPlayer, mMasuCnt = good.mMasuCnt, mMoves = moves }), "accepted: " + moves);
				play.reset(); // a new game still starts
				Assert.Equal(0, play.mReversi.getHistoryCnt());
				Assert.Equal(0, play.mPlayLock);
			}
			Assert.False(New(FourPlayers).restore(null));
		}

		[Theory]
		[InlineData(1)]
		[InlineData(3)]
		public void AMoveIsSavedBeforeTheCpusAnswerAndTheyAnswerAfterARestart(int player)
		{
			var play = Game(AgainstCpu, player);
			var before = play.mReversi.getHistoryCnt();
			var saves = new List<ReversiSave>();
			play.moves = (record, canUndo) => saves.Add(play.getSave());
			PlayFirstLegal(play);
			var save = saves.First();
			Assert.Equal(before + 1, save.mMoves.Split(' ').Length);
			var restored = New(AgainstCpu, player);

			Assert.True(restored.restore(save));

			Assert.StartsWith(save.mMoves + " ", restored.getSave().mMoves);
			Assert.Equal(player, restored.mCurColor);
			Assert.Equal(0, restored.mReversi.getColorEna(player));
			Assert.Equal(0, restored.mPlayLock);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void TheResultIsReportedBeforeTheEndAnimation(bool newGameWaits)
		{
			var play = Game(AgainstCpu, 1, 1);
			play.mSetting.mEndAnim = ReversiConst.DEF_END_ANIM_ON;
			play.mSetting.mEndDrawInterVal = 0;
			play.mSetting.mEndInterVal = 0;
			var results = 0;
			var tooEarly = false;
			System.Threading.Thread reset = null;
			play.gameResult = (winner, human, level) => results++;
			play.drawSingle = (y, x, sts, bk, text) =>
			{
				if (results == 0) tooEarly = true;
			};
			play.viewMsgDlg = (title, msg) => { };
			if (newGameWaits)
			{
				// A move holds the lock while it draws; a new game is asked for in that moment.
				play.drawSingle = (y, x, sts, bk, text) =>
				{
					if (reset != null) return;
					reset = new System.Threading.Thread(play.reset);
					reset.Start();
					System.Threading.SpinWait.SpinUntil(() => play.mResetPending != 0, 5000);
				};
				LastMoveOfBlack(play);
				play.reversiPlay(0, 2);
				Assert.True(reset.Join(20000));
			}
			else play.reversiPlayEnd();

			Assert.Equal(1, results);
			Assert.False(tooEarly);
		}

		/// <summary>Black ends the game with the square 0, 2.</summary>
		private static void LastMoveOfBlack(ReversiPlay play)
		{
			for (var y = 0; y < 8; y++) for (var x = 0; x < 8; x++) play.mReversi.setMasuStsForcibly(0, y, x);
			play.mReversi.setMasuStsForcibly(1, 0, 0);
			play.mReversi.setMasuStsForcibly(2, 0, 1);
			play.mReversi.AnalysisReversi(0, 0, 0, 0);
		}

		[Theory]
		[InlineData(1)] // the human ends the game
		[InlineData(2)] // a CPU ends it
		[InlineData(3)]
		public void TheResultIsReportedBeforeTheLastMoveIsDrawn(int player)
		{
			var play = Game(AgainstCpu, player);
			LastMoveOfBlack(play);
			var results = new List<(int, int, int)>();
			var early = 0;
			play.gameResult = (winner, human, level) => { results.Add((winner, human, level)); Assert.Null(play.getSave()); };
			play.drawSingle = (y, x, sts, bk, text) => { if (results.Count == 0) early++; };

			if (player == 1) play.reversiPlay(0, 2);
			else play.reversiPlaySub(1, 1);

			Assert.Equal((1, player, 0), Assert.Single(results));
			Assert.Equal(0, early);
		}

		[Fact]
		public void EveryGameReportsItsOwnResult()
		{
			var play = Game(AgainstCpu);
			var save = Game(AgainstCpu, moves: 1).getSave();
			var results = 0;
			play.gameResult = (winner, human, level) => results++;
			LastMoveOfBlack(play);
			play.reversiPlay(0, 2);
			play.reset();
			LastMoveOfBlack(play);
			play.reversiPlay(0, 2);
			Assert.Equal(2, results);

			Assert.True(play.restore(save));
			play.reversiPlayEnd();
			Assert.Equal(3, results);
		}

		[Fact]
		public void NewRulesDuringTheLastMoveDoNotChangeItsResult()
		{
			var play = Game(AgainstCpu);
			LastMoveOfBlack(play);
			var next = New(AgainstCpu, 2, 10).mSetting;
			next.mType = ReversiConst.DEF_TYPE_NOR;
			var results = new List<(int, int, int)>();
			System.Threading.Thread reset = null;
			play.gameResult = (winner, human, level) => results.Add((winner, human, level));
			play.drawSingle = (y, x, sts, bk, text) =>
			{
				if (reset != null) return;
				reset = new System.Threading.Thread(() => { play.mNextSetting = next; play.applyNextSetting(); });
				reset.Start();
				Assert.True(System.Threading.SpinWait.SpinUntil(() => play.mResetPending != 0, 5000));
				Assert.NotSame(next, play.mSetting);
			};

			play.reversiPlay(0, 2);

			Assert.True(reset.Join(20000));
			Assert.Equal((1, 1, 0), Assert.Single(results));
			Assert.Same(next, play.mSetting);
			Assert.Equal(1, play.mReversi.getHistoryCnt()); // the opening of the CPU on the new board
		}

		[Fact]
		public void ANewColorKeepsTheGameAndNewRulesStartAnother()
		{
			var play = Game(FourPlayers, moves: 2);
			play.mNextSetting = New(FourPlayers).mSetting;
			play.applyNextSetting();
			Assert.Same(play.mNextSetting, play.mSetting);
			Assert.Equal(2, play.mReversi.getHistoryCnt());

			play.mNextSetting = New(FourPlayers, size: 10).mSetting;
			play.applyNextSetting();
			Assert.Same(play.mNextSetting, play.mSetting);
			Assert.Equal(0, play.mReversi.getHistoryCnt());
			Assert.Equal(0, play.mPlayLock);
		}

		/// <summary>The settings change twice while a move is drawn. Only the last ones count.</summary>
		[Theory]
		[InlineData(10, 8)] // new rules, and back again
		[InlineData(8, 10)] // a color, then new rules
		[InlineData(10, 12)]
		public void TheLastSettingsWin(int first, int second)
		{
			var fresh = New(FourPlayers, size: second);
			fresh.reset();
			var stones = Board(fresh).Count(c => c != '0');
			var play = Game(FourPlayers, moves: 1);
			var last = New(FourPlayers, size: second).mSetting;
			var waiting = new List<System.Threading.Thread>();
			play.drawSingle = (y, x, sts, bk, text) =>
			{
				if (waiting.Count != 0) return;
				foreach (var setting in new[] { New(FourPlayers, size: first).mSetting, last })
				{
					play.mNextSetting = setting;
					var thread = new System.Threading.Thread(play.applyNextSetting);
					waiting.Add(thread);
					thread.Start();
					Assert.True(System.Threading.SpinWait.SpinUntil(() => thread.ThreadState == System.Threading.ThreadState.WaitSleepJoin, 5000));
				}
			};

			PlayFirstLegal(play);

			Assert.Equal(2, waiting.Count);
			Assert.All(waiting, thread => Assert.True(thread.Join(20000)));
			Assert.Same(last, play.mSetting);
			Assert.Equal(second * second, Board(play).Length);
			Assert.Equal(stones + play.mReversi.getHistoryCnt(), Board(play).Count(c => c != '0'));
			Assert.Equal(0, play.mResetPending);
			Assert.Equal(0, play.mPlayLock);
			PlayFirstLegal(play);
			Assert.True(play.mReversi.getHistoryCnt() > 0);
		}

		[Fact]
		public void OnlyAChangeOfTheRulesStartsANewGame()
		{
			var play = Game(AgainstCpu, 1, 1);
			ReversiSetting Changed(System.Action<ReversiSetting> change)
			{
				var setting = New(AgainstCpu).mSetting;
				change(setting);
				return setting;
			}

			Assert.True(play.canContinue(Changed(s => { })));
			Assert.True(play.canContinue(Changed(s => { s.mAssist = 0; s.mGameSpd = 2; s.mEndAnim = 1; })));
			Assert.False(play.canContinue(Changed(s => s.mMode = FourPlayers)));
			Assert.False(play.canContinue(Changed(s => s.mType = ReversiConst.DEF_TYPE_NOR)));
			Assert.False(play.canContinue(Changed(s => s.mPlayer = 2)));
			Assert.False(play.canContinue(Changed(s => s.mMasuCnt = 6)));
			var save = play.getSave();
			save.mMasuCnt = 6;
			Assert.False(New(AgainstCpu).restore(save));
			play.reversiPlayEnd();
			Assert.False(play.canContinue(Changed(s => { })));
		}
	}
}
