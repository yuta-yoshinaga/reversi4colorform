# Reversi4colorForm
リバーシアルゴリズムをC#で実装

## Description
リバーシのアルゴリズムをC#で実装したプロジェクトです。

## Features
- 黒、白、青、赤の 4 色で対戦します。CPU 3 人との対戦と、4 人での対戦ができます
- CPU の強さは 4 段階です。「やや強い」と「強い」は、乱数で最後まで打つ試し打ちを繰り返して、勝率の高い手を選びます
- 盤の大きさ、コマと盤の色、画面のテーマを選べます
- 待った (`UNDO`)、棋譜、最後に置かれたコマの印があります
- CPU 対戦の戦績を強さごとに数えます。待ったを使った対局は数えません
- 途中で閉じても、次に起動したときに続きから始められます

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
[Releases](https://github.com/yuta-yoshinaga/reversi4colorform/releases) から zip をダウンロードして展開し、`Reversi4colorForm.exe` を実行してください。Windows と .NET Framework 4.6.1 以降が必要です。署名がないため、Windows の警告が出たり、起動がブロックされたりすることがあります。

### Install
```sh
git clone https://github.com/yuta-yoshinaga/reversi4colorform.git
cd reversi4colorform
```

### Test
Docker または .NET SDK 10 が必要です。`bash scripts/lint.sh` でアプリと試験プロジェクトをビルドし、`bash scripts/test.sh` で Model の xUnit 試験を実行します。

### Deploy
[API Document](https://yuta-yoshinaga.github.io/reversi4colorform/)

## Future Releases
TensorFlowを使って、AIの更新がしたい。

## Contribution
1. Fork it  
2. Create your feature branch  
3. Commit your changes  
4. Push to the branch  
5. Create new Pull Request

## License
[MIT](LICENSE)