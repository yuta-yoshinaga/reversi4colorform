using System;
using System.Drawing;
using System.Text;
using Xunit;

namespace Reversi4colorForm.Tests
{
    // The expected boards are worked out by hand from the rules, not copied from a run.
    // 0: empty, 1: black, 2: white, 3: blue, 4: red
    public class ModelTest
    {
        private const string Initial8 =
            "00000000\n" +
            "00000000\n" +
            "00124300\n" +
            "00213400\n" +
            "00132400\n" +
            "00314200\n" +
            "00000000\n" +
            "00000000\n";

        private const string Black26 =
            "00000000\n" +
            "00000000\n" +
            "00111110\n" +
            "00213100\n" +
            "00131400\n" +
            "00314200\n" +
            "00000000\n" +
            "00000000\n";

        private static MyReversi Board8()
        {
            var board = new MyReversi(8, 20);
            board.reset();
            return board;
        }

        private static string Dump(MyReversi board, int size)
        {
            var text = new StringBuilder();
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++) text.Append(board.getMasuSts(y, x));
                text.Append('\n');
            }
            return text.ToString();
        }

        [Fact]
        public void ResetPlacesFourBlocksOfFourColors()
        {
            Assert.Equal(Initial8, Dump(Board8(), 8));
        }

        [Fact]
        public void ResetPlacesTheBlocksApartOnTheDefaultBoard()
        {
            var play = new ReversiPlay { mSetting = new ReversiSetting() };
            play.reset();
            const string empty = "000000000000\n";
            Assert.Equal(
                empty + empty + empty +
                "000120043000\n" +
                "000210034000\n" +
                empty + empty +
                "000130024000\n" +
                "000310042000\n" +
                empty + empty + empty,
                Dump(play.mReversi, 12));
        }

        [Fact]
        public void MoveFlipsEveryOtherColorBetweenOwnStones()
        {
            var board = Board8();
            Assert.Equal(0, board.setMasuSts(1, 2, 6));
            Assert.Equal(Black26, Dump(board, 8));
            Assert.Equal(10, board.getBetCnt(1));
            Assert.Equal(2, board.getBetCnt(2));
            Assert.Equal(3, board.getBetCnt(3));
            Assert.Equal(2, board.getBetCnt(4));
        }

        [Fact]
        public void EveryColorStartsWithFourStones()
        {
            var board = Board8();
            Assert.Equal(
                (4, 4, 4, 4),
                (board.getBetCnt(1), board.getBetCnt(2), board.getBetCnt(3), board.getBetCnt(4)));
        }

        [Fact]
        public void RedWinsWithTheMostStones()
        {
            string message = null;
            var play = new ReversiPlay
            {
                mSetting = new ReversiSetting { mMode = 1, mGameSpd = 0, mMasuCnt = 8, mEndAnim = 0 },
                viewMsgDlg = (title, msg) => message = msg,
            };
            play.reset();
            // Red encloses black and white to the right, and white and blue diagonally.
            Assert.Equal(0, play.mReversi.setMasuSts(4, 2, 1));
            play.reversiPlayEnd();
            Assert.Equal(
                "プレイヤー1 = 3 プレイヤー2 = 2 プレイヤー3 = 3 プレイヤー4 = 9\nプレイヤー4の勝ちです。",
                message);
        }

        [Fact]
        public void MoveIsRecordedInTheHistory()
        {
            var board = Board8();
            Assert.Equal(0, board.setMasuSts(1, 2, 6));
            Assert.Equal(1, board.getHistoryCnt());
            var history = board.getHistory(0);
            Assert.Equal((1, 2, 6), (history.color, history.point.y, history.point.x));
        }

        [Theory]
        [InlineData(0, 0)] // touches no stone
        [InlineData(2, 2)] // occupied
        [InlineData(2, 1)] // the next stone is black, so nothing is enclosed
        public void MoveThatFlipsNothingIsRefused(int y, int x)
        {
            var board = Board8();
            Assert.Equal(-1, board.setMasuSts(1, y, x));
            Assert.Equal(Initial8, Dump(board, 8));
            Assert.Equal(0, board.getHistoryCnt());
        }

        [Theory]
        [InlineData(1, 2)]
        [InlineData(2, 3)]
        [InlineData(3, 4)]
        [InlineData(4, 1)]
        public void TurnsGoBlackWhiteBlueRed(int color, int next)
        {
            Assert.Equal(next, new ReversiPlay().getNextCol(color));
        }

        [Fact]
        public void PlayerGameGivesTheTurnToWhiteAfterBlack()
        {
            // Mode 1 has no CPU, and speed 0 does not wait.
            var play = new ReversiPlay
            {
                mSetting = new ReversiSetting { mMode = 1, mGameSpd = 0, mMasuCnt = 8 },
            };
            play.reset();
            play.mPlayLock = 0; // the form unlocks the game after drawing the board
            play.reversiPlay(2, 6);
            Assert.Equal(Black26, Dump(play.mReversi, 8));
            Assert.Equal(2, play.mCurColor);
        }

        [Theory]
        [InlineData(255, 0, 0, 0f)]
        [InlineData(0, 255, 0, 120f)]
        [InlineData(0, 0, 255, 240f)]
        public void PrimaryColorsConvertToHslAndBack(int r, int g, int b, float hue)
        {
            var hsl = HslColor.FromRgb(Color.FromArgb(r, g, b));
            Assert.Equal((hue, 1f, 0.5f), (hsl.H, hsl.S, hsl.L));
            var rgb = HslColor.ToRgb(hsl);
            Assert.Equal((r, g, b), ((int)rgb.R, (int)rgb.G, (int)rgb.B));
        }

        [Fact]
        public void HueOutsideTheCircleIsRefused()
        {
            Assert.Throws<ArgumentException>(() => new HslColor(360f, 1f, 0.5f));
            Assert.Equal(359f, new HslColor(359f, 1f, 0.5f).H);
        }
    }
}
