using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

namespace Reversi4colorForm
{
	/// @brief アプリデータを読み書きします。
	/// @fn class ReversiStorage
	public class ReversiStorage
	{
		private readonly string folder;
		private readonly List<Tuple<int, int, int>> unsavedResults = new List<Tuple<int, int, int>>();
		private ReversiRecord record = new ReversiRecord();

		/// @brief 既定のデータ保存先です。
		/// @fn string DefaultFolder
		public static string DefaultFolder => Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) + "\\Y.Y Magic\\Reversi4ColorForm";

		/// @brief データ保存先を設定します。
		/// @fn ReversiStorage(string folder)
		/// @param[in] folder データ保存先
		public ReversiStorage(string folder)
		{
			this.folder = folder;
		}

		/// @brief データファイルのパスを取得します。
		/// @fn string GetPath(string name)
		/// @param[in] name ファイル名
		/// @return データファイルのパス
		public string GetPath(string name)
		{
			return Path.Combine(this.folder, name);
		}

		/// @brief データ保存先フォルダーを作成します。
		/// @fn void EnsureFolder()
		public void EnsureFolder()
		{
			Directory.CreateDirectory(this.folder);
		}

		/// @brief 設定を読み込み、無ければ既定値を保存します。
		/// @fn ReversiSetting LoadSetting()
		/// @return 読み込んだ設定
		public ReversiSetting LoadSetting()
		{
			this.EnsureFolder();
			ReversiSetting setting = this.LoadSettingXml(this.GetPath("AppSetting.xml"));
			if (setting == null)
			{
				setting = new ReversiSetting();
				this.SaveSetting(setting);
			}
			return setting;
		}

		/// @brief 設定を保存します。
		/// @fn void SaveSetting(ReversiSetting setting)
		/// @param[in] setting 保存する設定
		public void SaveSetting(ReversiSetting setting)
		{
			this.SaveSettingXml(this.GetPath("AppSetting.xml"), setting);
		}

		/// @brief 設定XMLを読み込みます。
		/// @fn ReversiSetting LoadSettingXml(string path)
		/// @param[in] path 設定XMLファイルパス
		/// @return 設定オブジェクト
		private ReversiSetting LoadSettingXml(string path)
		{
			ReversiSetting ret = null;
			try
			{
				XmlSerializer serializer = new XmlSerializer(typeof(ReversiSetting));
				ret = new ReversiSetting();
				using (FileStream fsr = new FileStream(path, FileMode.Open))
				{
					ret = (ReversiSetting)serializer.Deserialize(fsr);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("LoadSettingXml() : " + ex.Message);
				Console.WriteLine("LoadSettingXml() : " + ex.StackTrace);
				ret = null;
			}
			return ret;
		}

		/// @brief 設定XMLを保存します。
		/// @fn int SaveSettingXml(string path, ReversiSetting setting)
		/// @param[in] path 設定XMLファイルパス
		/// @param[in] setting 保存する設定
		/// @return 0なら成功、それ以外なら失敗
		private int SaveSettingXml(string path, ReversiSetting setting)
		{
			int ret = 0;
			try
			{
				XmlSerializer serializer = new XmlSerializer(typeof(ReversiSetting));
				using (FileStream fsw = new FileStream(path, FileMode.Create))
				{
					serializer.Serialize(fsw, setting);
				}
			}
			catch (Exception exl)
			{
				Console.WriteLine("SaveSettingXml() : " + exl.Message);
				Console.WriteLine("SaveSettingXml() : " + exl.StackTrace);
				ret = -1;
			}
			return ret;
		}

		/// @brief 戦績を取得します。
		/// @fn ReversiRecord Record
		/// @return 現在の戦績
		public ReversiRecord Record { get { return this.record; } }

		/// @brief 戦績を読み込みます。
		/// @fn void LoadRecord()
		public void LoadRecord()
		{
			this.record = this.Load<ReversiRecord>("Record.xml") ?? new ReversiRecord();
		}

		/// @brief 対局結果を戦績に加えます。
		/// @fn void AddResult(int winner, int player, int level)
		/// @param[in] winner 勝者
		/// @param[in] player プレイヤー
		/// @param[in] level CPUの強さ
		public void AddResult(int winner, int player, int level)
		{
			if (player == 0) return;
			this.unsavedResults.Add(Tuple.Create(winner, player, level));
			ReversiRecord record = this.Load<ReversiRecord>("Record.xml");
			if (record != null)
			{
				foreach (Tuple<int, int, int> result in this.unsavedResults) record.add(result.Item1, result.Item2, result.Item3);
				this.record = record;
			}
			else this.Record.add(winner, player, level);
			if (this.Save("Record.xml", this.Record)) this.unsavedResults.Clear();
		}

		/// @brief 対局を読み込みます。
		/// @fn ReversiSave LoadGame()
		/// @return 保存された対局、無ければnull
		public ReversiSave LoadGame()
		{
			return this.Load<ReversiSave>("Save.xml");
		}

		/// @brief 対局を保存し、nullならファイルを削除します。
		/// @fn void SaveGame(ReversiSave save)
		/// @param[in] save 保存する対局
		public void SaveGame(ReversiSave save)
		{
			if (save != null)
			{
				this.Save("Save.xml", save);
				return;
			}
			try
			{
				File.Delete(this.GetPath("Save.xml"));
			}
			catch (Exception ex)
			{
				Console.WriteLine("SaveGame() : " + ex.Message);
			}
		}

		/// @brief XMLファイルを読み込みます。
		/// @fn T Load<T>(string name)
		/// @param[in] name ファイル名
		/// @return 読み込んだ値、失敗時はnull
		public T Load<T>(string name) where T : class
		{
			string path = this.GetPath(name);
			if (!File.Exists(path)) return null;
			try
			{
				using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
				{
					return (T)new XmlSerializer(typeof(T)).Deserialize(stream);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("LoadXmlFile() : " + ex.Message);
				return null;
			}
		}

		/// @brief XMLファイルを保存します。
		/// @fn bool Save<T>(string name, T value)
		/// @param[in] name ファイル名
		/// @param[in] value 保存する値
		/// @return 保存が成功したかどうか
		public bool Save<T>(string name, T value)
		{
			string path = this.GetPath(name);
			string temp = path + ".tmp";
			try
			{
				using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
				{
					new XmlSerializer(typeof(T)).Serialize(stream, value);
				}
				if (File.Exists(path)) File.Replace(temp, path, null);
				else File.Move(temp, path);
				return true;
			}
			catch (Exception ex)
			{
				Console.WriteLine("SaveXmlFile() : " + ex.Message);
				return false;
			}
		}
	}
}
