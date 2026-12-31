using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Reversi4colorForm
{
    static class Program
    {
        /// <summary>
        /// アプリケーションの表示設定を構成します。
        /// </summary>
        static void ConfigureLook()
        {
            Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetDefaultFont(new Font("MS UI Gothic", 9F));
        }

        /// <summary>
        /// アプリケーションのメイン エントリ ポイントです。
        /// </summary>
        [STAThread]
        static void Main()
        {
            ConfigureLook();
            Application.Run(new Reversi());
        }
    }
}
