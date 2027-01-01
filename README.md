# Reversi4colorForm
[![CI](https://github.com/yuta-yoshinaga/reversi4colorform/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/yuta-yoshinaga/reversi4colorform/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/yuta-yoshinaga/reversi4colorform)](https://github.com/yuta-yoshinaga/reversi4colorform/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

リバーシアルゴリズムをC#で実装

## Description
リバーシのアルゴリズムをC#で実装したプロジェクトです。

## Rules
- プレイヤー 1（黒）、2（白）、3（青）、4（赤）の順に打ちます
- 相手のコマを自分のコマで挟むと、自分の色になります。挟むコマは何色が混ざっていてもかまいません
- 置ける場所がないプレイヤーの番は飛ばします
- 誰も置けなくなったら終わりで、コマが一番多いプレイヤーの勝ちです。一番多いプレイヤーが 2 人以上なら引き分けです

## Features
- 黒、白、青、赤の 4 色で対戦します。CPU 3 人との対戦と、4 人での対戦ができます
- CPU の強さは 4 段階です。「やや強い」と「強い」は、乱数で最後まで打つ試し打ちを繰り返して、勝率の高い手を選びます
- 盤の大きさ (6×6 から 20×20)、コマと盤の色、画面のテーマを選べます
- 待った (`UNDO`)、棋譜、最後に置かれたコマの印があります
- CPU 対戦の戦績を強さごとに数えます。待ったを使った対局は数えません
- 途中で閉じても、次に起動したときに続きから始められます
- 新しい版が出ると知らせ、選べばアプリが自分で入れ替わります

### キーボード操作
| キー | 動作 |
| --- | --- |
| 矢印キー | マスを選ぶ |
| Enter、Space | 選んだマスに置く |
| Esc | マスの選択をやめる |
| Ctrl+Z | 待った |
| F2 | 新しい対局 |

## Usage
### Download
[Releases](https://github.com/yuta-yoshinaga/reversi4colorform/releases) から `Reversi4colorForm-Setup-X.Y.Z.exe` または zip をダウンロードできます。対応 OS は 64-bit Windows 10 または 11 です。.NET のインストールは不要です。32-bit Windows と Windows 7 / 8 は動作しません。これらの OS では 1.2.0 が最終バージョンです。インストーラーは管理者権限なしで現在のユーザーにインストールされ、アプリ一覧から削除できます。アンインストール後も設定、対局記録、進行中の対局は `C:\ProgramData\Y.Y Magic\Reversi4ColorForm` に残ります。zip はインストール不要で、展開して `Reversi4colorForm.exe` を実行してください。`.sha256` ファイルでダウンロードしたファイルを確認できます。署名がないため SmartScreen の警告が出た場合は、「詳細情報」→「実行」を選んでください。起動がブロックされることもあります。

### Update
起動時に 1 日 1 回 GitHub で最新リリースを確認し、新しい版があればお知らせします。「はい」を選ぶとダウンロード、検証、入れ替えを行い、アプリを開き直します。対局は続きから遊べます。自動で更新することはありません。SETTING の「更新」から「今すぐ確認」を使え、起動時の確認もオフにできます。zip 版はダウンロードページを開くだけです。対局や設定は送信しません。1.2.0 以前にはこの機能がないため、新しい版を一度手動でインストールしてください。

### Install
```sh
git clone https://github.com/yuta-yoshinaga/reversi4colorform.git
cd reversi4colorform
```

### Test
Docker または .NET SDK 10 が必要です。`bash scripts/lint.sh` でアプリと試験プロジェクトをビルドし、`bash scripts/test.sh` で Model の xUnit 試験を実行します。

### Deploy
[API Document](https://yuta-yoshinaga.github.io/reversi4colorform/)

## ほかの版

同じリバーシを、ほかの言語でも作っています。

2 色のアプリ: [Electron（Windows・Mac・Linux）](https://github.com/yuta-yoshinaga/electron_reversi) ／ [WPF（Windows）](https://github.com/yuta-yoshinaga/reversiwpf) ／ [Windows Forms（Windows）](https://github.com/yuta-yoshinaga/reversiform)

4 色のアプリ: [Electron（Windows・Mac・Linux）](https://github.com/yuta-yoshinaga/electron_reversi4color) ／ [WPF（Windows）](https://github.com/yuta-yoshinaga/reversi4colorwpf)

ブラウザで遊べる 2 色の版: [Go](https://github.com/yuta-yoshinaga/reversigo) ／ [Rust](https://github.com/yuta-yoshinaga/reversirust) ／ [Zig](https://github.com/yuta-yoshinaga/reversizig) ／ [Kotlin](https://github.com/yuta-yoshinaga/reversikotlin) ／ [Swift](https://github.com/yuta-yoshinaga/reversiswift) ／ [Haskell](https://github.com/yuta-yoshinaga/reversihaskell) ／ [Elixir](https://github.com/yuta-yoshinaga/reversielixir) ／ [Ruby](https://github.com/yuta-yoshinaga/reversiruby) ／ [PHP](https://github.com/yuta-yoshinaga/reversiphp) ／ [Python](https://github.com/yuta-yoshinaga/ReversiPython) ／ [Java](https://github.com/yuta-yoshinaga/reversijava) ／ [Spring Boot](https://github.com/yuta-yoshinaga/reversispring) ／ [Node.js](https://github.com/yuta-yoshinaga/reversinodejs) ／ [ASP.NET Core](https://github.com/yuta-yoshinaga/ReversiAspDotNetCore)

ブラウザで遊べる 4 色の版: [Java](https://github.com/yuta-yoshinaga/reversi4colorjava) ／ [PHP](https://github.com/yuta-yoshinaga/reversi4colorphp)

## Contribution
1. Fork it  
2. Create your feature branch  
3. Commit your changes  
4. Push to the branch  
5. Create new Pull Request

## License
[MIT](LICENSE)
