using Reversi4colorForm;
using Xunit;

namespace Reversi4colorForm.Tests
{
	/// <summary>
	/// The result message of ReversiPlay. A tie for the most stones is a draw, except
	/// that a human against the CPU who does not share it has lost.
	/// </summary>
	public class ReversiPlayEndTest
	{
		private const int AgainstCpu = 0;
		private const int FourPlayers = 1;

		private static string Result(int mode, int player, int black, int white, int blue, int red)
		{
			var play = new ReversiPlay();
			play.mSetting.mMode = mode;
			play.mSetting.mEndAnim = 0;
			play.mCurColor = player;
			play.mReversi.setMasuCnt(8);
			for (var y = 0; y < 8; y++)
			{
				for (var x = 0; x < 8; x++)
				{
					play.mReversi.setMasuStsForcibly(0, y, x);
				}
			}
			var counts = new[] { black, white, blue, red };
			for (var i = 0; i < 4; i++)
			{
				for (var x = 0; x < counts[i]; x++)
				{
					play.mReversi.setMasuStsForcibly(i + 1, i * 2, x);
				}
			}
			play.mReversi.AnalysisReversi(0, 0, 0, 0);
			var messages = "";
			play.viewMsgDlg = (title, msg) => messages += title + "|" + msg;

			play.reversiPlayEnd();

			return messages;
		}

		[Theory]
		[InlineData(5, 3, 2, 1, "プレイヤー1の勝ちです。")]
		[InlineData(3, 5, 2, 1, "プレイヤー2の勝ちです。")]
		[InlineData(3, 2, 5, 1, "プレイヤー3の勝ちです。")]
		[InlineData(3, 2, 1, 5, "プレイヤー4の勝ちです。")]
		[InlineData(5, 5, 2, 1, "引き分けです。")]
		[InlineData(1, 2, 5, 5, "引き分けです。")]
		[InlineData(5, 1, 5, 5, "引き分けです。")]
		[InlineData(4, 4, 4, 4, "引き分けです。")]
		[InlineData(5, 3, 3, 3, "プレイヤー1の勝ちです。")] // a tie below the top
		public void FourPlayersShareADrawOnATieForTheMost(int black, int white, int blue, int red, string result)
		{
			Assert.Equal(
				$"ゲーム終了|プレイヤー1 = {black} プレイヤー2 = {white} プレイヤー3 = {blue} プレイヤー4 = {red}\n{result}",
				Result(FourPlayers, 1, black, white, blue, red));
		}

		[Theory]
		[InlineData(1, 5, 3, 2, 1, "あなたの勝ちです。")]
		[InlineData(4, 1, 3, 2, 5, "あなたの勝ちです。")]
		[InlineData(2, 5, 3, 2, 1, "あなたの負けです。")]
		[InlineData(1, 5, 5, 2, 1, "引き分けです。")]
		[InlineData(2, 5, 5, 2, 1, "引き分けです。")]
		[InlineData(3, 5, 5, 2, 1, "あなたの負けです。")] // the tie is between two CPUs
		[InlineData(3, 4, 4, 4, 4, "引き分けです。")]
		public void HumanAgainstCpuLosesATieOfOthers(int player, int black, int white, int blue, int red, string result)
		{
			Assert.EndsWith(result, Result(AgainstCpu, player, black, white, blue, red));
		}
	}
}
