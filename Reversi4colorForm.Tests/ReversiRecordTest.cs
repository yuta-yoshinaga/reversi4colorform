using System.IO;
using System.Xml.Serialization;
using Reversi4colorForm;
using Xunit;

namespace Reversi4colorForm.Tests
{
	/// <summary>The results of the human against the CPUs, counted for each strength.</summary>
	public class ReversiRecordTest
	{
		private const int None = ReversiConst.REVERSI_STS_NONE;

		[Theory]
		[InlineData(ReversiConst.DEF_TYPE_EASY)]
		[InlineData(ReversiConst.DEF_TYPE_NOR)]
		[InlineData(ReversiConst.DEF_TYPE_HARD)]
		public void AResultIsCountedForItsStrengthOnly(int type)
		{
			var record = new ReversiRecord();

			record.add(3, 3, type);
			record.add(3, 3, type);
			record.add(None, 3, type);
			record.add(1, 3, type);
			record.add(2, 3, type);
			record.add(4, 3, type);

			for (var i = 0; i < 4; i++)
			{
				Assert.Equal(i == type ? 2 : 0, record.getWin(i));
				Assert.Equal(i == type ? 1 : 0, record.getDraw(i));
				Assert.Equal(i == type ? 3 : 0, record.getLose(i));
			}
		}

		[Theory]
		[InlineData(1, 0, 0)] // no human: four players, or a move was taken back
		[InlineData(1, 1, -1)]
		[InlineData(1, 1, 4)]
		public void OtherGamesAreNotCounted(int winner, int player, int type)
		{
			var record = new ReversiRecord();

			record.add(winner, player, type);

			for (var i = 0; i < 4; i++) Assert.Equal(0, record.getWin(i) + record.getDraw(i) + record.getLose(i));
		}

		[Fact]
		public void TheRecordSurvivesXml()
		{
			var record = new ReversiRecord();
			record.add(1, 1, ReversiConst.DEF_TYPE_HARD);
			record.add(None, 1, ReversiConst.DEF_TYPE_EASY);
			var serializer = new XmlSerializer(typeof(ReversiRecord));
			var text = new StringWriter();
			serializer.Serialize(text, record);

			var loaded = (ReversiRecord)serializer.Deserialize(new StringReader(text.ToString()));

			Assert.Equal(1, loaded.getWin(ReversiConst.DEF_TYPE_HARD));
			Assert.Equal(1, loaded.getDraw(ReversiConst.DEF_TYPE_EASY));
			Assert.Equal(0, loaded.getWin(ReversiConst.DEF_TYPE_EASY));
		}

		[Theory]
		[InlineData("<ReversiRecord />")]
		[InlineData("<ReversiRecord><mWin><int>7</int></mWin></ReversiRecord>")]
		public void AShortFileStillCounts(string xml)
		{
			var record = (ReversiRecord)new XmlSerializer(typeof(ReversiRecord)).Deserialize(new StringReader(xml));

			record.add(1, 1, ReversiConst.DEF_TYPE_HARD);

			Assert.Equal(xml.Contains("7") ? 7 : 0, record.getWin(0));
			Assert.Equal(1, record.getWin(ReversiConst.DEF_TYPE_HARD));
		}
	}
}
