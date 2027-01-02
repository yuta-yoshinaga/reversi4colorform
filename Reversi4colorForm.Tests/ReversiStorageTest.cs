using System;
using System.IO;
using Reversi4colorForm;
using Xunit;

namespace Reversi4colorForm.Tests
{
	/// <summary>データの読み書きと戦績加算を確認します。</summary>
	public class ReversiStorageTest
	{
		/// @brief 一時フォルダーで処理を実行します。
		/// @fn void WithFolder(Action<string> action)
		/// @param[in] action フォルダーを使う処理
		private static void WithFolder(Action<string> action)
		{
			string folder = Path.Combine(Path.GetTempPath(), "ReversiStorageTest-" + Guid.NewGuid().ToString("N"));
			try
			{
				Directory.CreateDirectory(folder);
				action(folder);
			}
			finally
			{
				if (Directory.Exists(folder)) Directory.Delete(folder, true);
			}
		}

		/// @brief 設定が無い場合は既定値を作って保存します。
		/// @fn void MissingSettingIsCreated()
		[Fact]
		public void MissingSettingIsCreated()
		{
			WithFolder(folder =>
			{
				var storage = new ReversiStorage(folder);

				ReversiSetting setting = storage.LoadSetting();

				Assert.NotNull(setting);
				Assert.True(File.Exists(storage.GetPath("AppSetting.xml")));
			});
		}

		/// @brief 壊れた設定を既定値に置き換えます。
		/// @fn void CorruptSettingIsReplaced()
		[Fact]
		public void CorruptSettingIsReplaced()
		{
			WithFolder(folder =>
			{
				var storage = new ReversiStorage(folder);
				File.WriteAllText(storage.GetPath("AppSetting.xml"), "broken");

				Assert.NotNull(storage.LoadSetting());
				Assert.Contains("<ReversiSetting", File.ReadAllText(storage.GetPath("AppSetting.xml")));
			});
		}

		/// @brief 設定を保存して読み直します。
		/// @fn void SettingRoundTrips()
		[Fact]
		public void SettingRoundTrips()
		{
			WithFolder(folder =>
			{
				var storage = new ReversiStorage(folder);
				storage.LoadSetting();
				var setting = new ReversiSetting { mTheme = 2 };

				storage.SaveSetting(setting);

				Assert.Equal(2, storage.LoadSetting().mTheme);
			});
		}

		/// @brief 対局を保存して読み直し、nullでファイルを消します。
		/// @fn void GameRoundTripsAndNullDeletes()
		[Fact]
		public void GameRoundTripsAndNullDeletes()
		{
			WithFolder(folder =>
			{
				var storage = new ReversiStorage(folder);
				var save = new ReversiSave { mMode = 1, mType = 2, mPlayer = 3, mMasuCnt = 12, mMoves = "moves" };

				storage.SaveGame(save);

				Assert.Equal("moves", storage.LoadGame().mMoves);
				storage.SaveGame(null);
				Assert.False(File.Exists(storage.GetPath("Save.xml")));
			});
		}

		/// @brief 壊れた対局を読み込むとnullになります。
		/// @fn void CorruptGameIsNull()
		[Fact]
		public void CorruptGameIsNull()
		{
			WithFolder(folder =>
			{
				var storage = new ReversiStorage(folder);
				File.WriteAllText(storage.GetPath("Save.xml"), "broken");

				Assert.Null(storage.LoadGame());
			});
		}

		/// @brief 別の保存処理が加えた結果を読み直して加算します。
		/// @fn void ResultsFromAnotherStorageAreKept()
		[Fact]
		public void ResultsFromAnotherStorageAreKept()
		{
			WithFolder(folder =>
			{
				var first = new ReversiStorage(folder);
				var second = new ReversiStorage(folder);
				first.LoadRecord();
				second.LoadRecord();

				first.AddResult(1, 1, 0);
				second.AddResult(2, 1, 0);
				first.AddResult(1, 1, 0);

				Assert.Equal(2, first.Record.getWin(0));
				Assert.Equal(1, first.Record.getLose(0));
			});
		}

		/// @brief プレイヤーが0の結果を加算しません。
		/// @fn void NoPlayerResultIsIgnored()
		[Fact]
		public void NoPlayerResultIsIgnored()
		{
			WithFolder(folder =>
			{
				var storage = new ReversiStorage(folder);
				storage.LoadRecord();

				storage.AddResult(1, 0, 0);

				Assert.Equal(0, storage.Record.getWin(0));
				Assert.False(File.Exists(storage.GetPath("Record.xml")));
			});
		}

		/// @brief 戦績を保存して別の保存クラスで読み直します。
		/// @fn void RecordRoundTrips()
		[Fact]
		public void RecordRoundTrips()
		{
			WithFolder(folder =>
			{
				var storage = new ReversiStorage(folder);
				storage.LoadRecord();

				storage.AddResult(1, 1, 0);

				var loaded = new ReversiStorage(folder);
				loaded.LoadRecord();
				Assert.Equal(1, loaded.Record.getWin(0));
			});
		}

		/// @brief 保存できなかった結果を、別の窓の結果が入ったファイルにも後から加えます。
		/// @fn void UnsavedResultsAreAddedLater()
		[Fact]
		public void UnsavedResultsAreAddedLater()
		{
			WithFolder(folder =>
			{
				var storage = new ReversiStorage(folder);
				storage.LoadRecord();
				Directory.CreateDirectory(storage.GetPath("Record.xml"));
				storage.AddResult(1, 1, 0);
				Directory.Delete(storage.GetPath("Record.xml"));
				var other = new ReversiStorage(folder);
				other.LoadRecord();
				other.AddResult(0, 1, 0);

				storage.AddResult(2, 1, 0);

				var loaded = new ReversiStorage(folder);
				loaded.LoadRecord();
				Assert.Equal(1, loaded.Record.getWin(0));
				Assert.Equal(1, loaded.Record.getDraw(0));
				Assert.Equal(1, loaded.Record.getLose(0));
			});
		}

		/// @brief 保存失敗を例外にせず、後の追加時の現行動作を保ちます。
		/// @fn void FailedSavesDoNotThrowAndKeepCurrentBehavior()
		[Fact]
		public void FailedSavesDoNotThrowAndKeepCurrentBehavior()
		{
			WithFolder(folder =>
			{
				var storage = new ReversiStorage(folder);
				storage.LoadRecord();
				Directory.CreateDirectory(storage.GetPath("Record.xml"));
				Directory.CreateDirectory(storage.GetPath("Save.xml"));
				Directory.CreateDirectory(storage.GetPath("AppSetting.xml"));

				storage.AddResult(1, 1, 0);
				storage.SaveGame(new ReversiSave { mMoves = "unsaved" });
				storage.SaveSetting(new ReversiSetting { mTheme = 3 });

				Directory.Delete(storage.GetPath("Record.xml"));
				Directory.Delete(storage.GetPath("Save.xml"));
				Directory.Delete(storage.GetPath("AppSetting.xml"));
				storage.AddResult(2, 1, 0);

				Assert.Equal(1, storage.Record.getWin(0));
				Assert.Equal(1, storage.Record.getLose(0));
				Assert.Null(storage.LoadGame());
				Assert.Equal(0, storage.LoadSetting().mTheme);
			});
		}
	}
}
