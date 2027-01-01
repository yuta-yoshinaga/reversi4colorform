using System.IO;
using System.Linq;
using Reversi4colorForm;
using Xunit;

namespace Reversi4colorForm.Tests
{
	public class Reversi6BoardTest
	{
		[Fact]
		public void TheOpeningHasFourStonesOfEachColorAndALegalBlackMove()
		{
			var board = new MyReversi(ReversiConst.DEF_MASU_CNT_MAX_VAL, ReversiConst.DEF_MASU_CNT_MAX_VAL);
			Assert.Equal(0, board.setMasuCnt(6));
			board.reset();

			Assert.Equal(new[] { 4, 4, 4, 4 }, Enumerable.Range(1, 4).Select(board.getBetCnt));
			Assert.True(board.getPointCnt(ReversiConst.REVERSI_STS_BLACK) > 0);
		}

		[Theory]
		[InlineData(ReversiConst.DEF_TYPE_EASY)]
		[InlineData(ReversiConst.DEF_TYPE_NOR)]
		[InlineData(ReversiConst.DEF_TYPE_FAIR)]
		[InlineData(ReversiConst.DEF_TYPE_HARD)]
		public void FourCpusFinishA6By6Game(int type)
		{
			var play = new ReversiPlay();
			play.mSetting.mMode = ReversiConst.DEF_MODE_ONE;
			play.mSetting.mType = type;
			play.mSetting.mMasuCnt = 6;
			play.mSetting.mGameSpd = ReversiConst.DEF_GAME_SPD_FAST;
			play.mSetting.mEndAnim = ReversiConst.DEF_END_ANIM_OFF;
			play.reset();
			const string lateGame = "144140" + "212222" + "024311" + "121114" + "441434" + "141433";
			for (var i = 0; i < lateGame.Length; i++) play.mReversi.setMasuStsForcibly(lateGame[i] - '0', i / 6, i % 6);
			play.mReversi.AnalysisReversi(0, 0, 0, 0);

			for (var turn = 0; turn < 8 && play.mReversi.getGameEndSts() == 0; turn++)
			{
				var color = turn % 4 + 1;
				if (play.mReversi.getColorEna(color) == 0) Assert.Equal(1, play.reversiPlayCpu(color, 1));
			}

			Assert.NotEqual(0, play.mReversi.getGameEndSts());
			Assert.InRange(Enumerable.Range(0, 6).Sum(y => Enumerable.Range(0, 6).Count(x => play.mReversi.getMasuSts(y, x) != ReversiConst.REVERSI_STS_NONE)), 0, 36);
		}

		[Fact]
		public void TheSixSquareSettingOptionIsEnabled()
		{
			var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
			while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Reversi4colorForm", "SettingForm.Designer.cs"))) directory = directory.Parent;
			Assert.NotNull(directory);
			var designer = File.ReadAllText(Path.Combine(directory.FullName, "Reversi4colorForm", "SettingForm.Designer.cs"));
			var start = designer.IndexOf("// radioButtonMasuCntMenu1", System.StringComparison.Ordinal);
			var end = designer.IndexOf("// pictureBoxPlayerColor1", start, System.StringComparison.Ordinal);
			Assert.True(start >= 0 && end > start);
			Assert.DoesNotContain("radioButtonMasuCntMenu1.Enabled = false", designer.Substring(start, end - start));
		}
	}
}
