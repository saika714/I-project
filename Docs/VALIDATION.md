# Phase 0〜1 検証記録

## 試合・練習モード、走塁・得点曲・球種（2026-11-26）

[操作と調整方法](MATCH_AND_PRACTICE.md)に対応。元プロジェクトの設定やEditor状態に影響を与えないよう、一時コピー `/private/tmp/SoftballMatchValidation` をUnity **6000.6.8f1 / macOS / Apple Silicon** で検証した。最終検証後、Assetsの内容が作業フォルダと一致することを確認した。

| 確認 | 結果と範囲 |
|---|---|
| Domain / Applicationコンパイル | Mono C# 7.2で成功。Unityへの依存なし |
| Unityコンパイル | 成功。最終PlayModeログにC#エラー・警告なし |
| EditMode | **40/40成功**。`TestResults/MatchModes/EditMode.xml`。既存25件と、進塁距離の境界、満塁ホームラン、占塁、ポーズとリセット、重複加点防止、球種ごとの到達点・打撃、投球中の球種変更禁止など15件 |
| PlayMode | **8/8成功**。`TestResults/MatchModes/PlayMode.xml`。既存5件と新規3件。メニュー選択→打撃→走塁→得点→再挑戦、Input SystemのW入力とキーを離した停止、走るボタン、ポーズ、球種ボタン、曲の差し替えと再生を確認 |
| 矢印 | 走者が1塁を通過すると、フィールドの矢印が2塁へ切り替わる座標をテスト。ミニマップの矢印も目視確認 |
| 音楽 | 設定したAudioClipを得点時に再生し、リセットで停止すること、表示破棄時に外部のクリップを破棄しないことを自動確認。未設定時の合成ファンファーレ参照も確認 |
| 日英画面 | メニュー、走塁、得点結果、カーブ練習を1600×900で描画。最終の走塁英語・2塁への進行日本語、日英メニュー、日本語得点・カーブ練習を目視確認。`TestResults/MatchModes/` |
| 構成検査 | `python3 Tools/validate_project.py`成功。今回の変更ファイルの`git diff --check`成功 |

初回の制限内Unity起動はライセンスサービスへ接続できず停止したため、その検証プロセスを終了して制限外実行で完了した。検証ログにはC#以外のUnity・ライセンス等の警告があり、全ログ警告ゼロを意味しない。

作業開始時点から変更されていた `ProjectSettings/ProjectAuditorSettings.asset` は保持した。この既存変更には末尾空白があり、全体の`git diff --check`はそれを検出する。今回の差分のチェックはこのファイルを除外して実施した。

未検証: 実物キーボード・マウスでの操作感と音楽の試聴、別解像度・OS、Standalone、HMD実機。試合モードは既定5球の攻撃チャレンジで、正式なイニング・守備・アウトのルールは未実装。

以下は過去の検証記録。

実行日: 2026-11-09（日本時間）。成功結果のXMLはリポジトリ直下のTestResultsに保存。最新の打者視点・英語初期表示・球場変更は末尾の節と[調整ガイド](FIRST_PERSON_STADIUM.md)を参照。

## 現在の統一環境

ユーザーの指定により **Unity 6000.6.8f1 / macOS / Apple Silicon** に統一。URP **17.6.0**、Input System **1.20.1**、UGUI **2.6.0**、Test Framework **1.8.0**、AI Navigation **2.0.16**、Timeline **6.6.0**をmanifest/lockに反映した。テストスクリプトもProjectVersion.txtからEditorを選択する。実インポートでURP Global Settings、ShaderGraph Settings、Player Settings、ProjectAuditor Settingsも新Editor用に更新・生成された。

初回実装時は元の6000.5.2f1指定を残し、一時コピーの6000.6.8f1でテストした。その後、今回の依頼で実プロジェクトも同バージョンに統一した。古い環境への再検証は現在の受入条件に含めない。

## 初回Phase 0〜1の実行結果

| 確認 | 結果 | 根拠/範囲 |
|---|---|---|
| 純粋C#コンパイル | 成功 | Mono mcs / C# 7.2でDomainとApplicationをライブラリにコンパイル |
| Unityコンパイル | 成功 | 統一後の実プロジェクトを6000.6.8f1でインポート・コンパイル。C#コンパイルエラーなし |
| アセット生成 | 成功 | ProjectSetupから3シーン、設定、Primitive Prefab、マテリアル、バックアップを作成 |
| EditMode | **24/24成功** | 統一後の実プロジェクトで再実行。TestResults/EditMode.xml |
| PlayMode | **2/2成功** | 統一後の実プロジェクトで描画なし再実行。TestResults/PlayMode.xml |
| 描画確認 | 確認済み | 初回の同バージョンの一時コピーで、1600×900のメニュー英語/日本語、球場、結果のPNGを目視確認 |
| リポジトリ構成 | 確認済み | Tools/validate_project.pyでGUID/meta・参照・入力名・日英キー・層の依存方向・バックアップ・Docsリンク・パッケージlockを検査 |
| 原本保全 | 確認済み | 既存SampleSceneとバックアップのSHA-256一致。PackagesとProjectVersionは今回の統一対象として更新 |

### EditModeの対象

- 同条件投球の全サンプル一致と目標点到達。
- 両端判定では見落とす高速交差、同じ空間を異なる時刻に通る場合の非接触。
- アシストの有効幅と、離れた球には当たらないこと。
- フェア/ファウルの境界5条件。
- 地面の補間着地、円形フェンスの交差位置、高さを超えたフェア打球の分類。
- **アシストON/OFFそれぞれ10球連続**のタイミング入力。重複意図を送り続けても1球1接触・1結果で、ラウンド終了・リセットが整合すること。
- 早い/遅いスイング、見送り、結果が自動で次球へ進まないこと。
- Prepare/Windup/InFlight/InPlay/Feedbackでのポーズ停止とリセット。
- 不正状態遷移の拒否と不正設定値の拒否。

### PlayModeの対象

1. Bootstrap→MainMenuのUI開始ボタン→Stadium_PC→5球→各球の結果→ラウンド結果→再挑戦→ポーズ/リセット→メニュー。球ごとのシミュレーションは固定Tickをテストから進めて高速化。日英切替を各結果で実行。予期しないログ例外なし。
2. 仮想KeyboardにSpaceイベントを送り、**Input System→DesktopBatInputSource→Unity Update→Session**を経由してスイングと接触が発生すること、Unity Update中のポーズ/再開で球が停止/再移動すること。

バッチ起動時はGameビューにフォーカスがないため、入力テスト内だけフォーカス制限を解除し、finallyで元のInputSettingsへ戻している。ゲーム本体のフォーカス設定は変更していない。

描画用PNGはURPのSingleCameraRequestで1600×900に出力。実画面の全解像度・全フォント環境や人の操作感を保証するものではない。

### 実行途中で判明した点

- 最初のサンドボックス内Unity起動はUPMソケットのEPERMで失敗。許可された制限外実行で再試行し、コンパイル・テストを完了。
- システム付属の旧NUnitでの試行はNUnit APIの版不一致でコンパイル不可。最終結果はUnity Test RunnerのNUnitを使用。製品コード単独のmcsコンパイルは成功。
- 初回の追加Spaceテストはバッチの入力フォーカスにより失敗。テスト内のフォーカス設定を修正して確認。
- 統一後の描画なし実行では再開テストの30フレーム待機が1/120秒に届かず失敗。経過時間を上限に移動の発生を待つ方式へ修正し、実プロジェクトの最終実行は2/2成功。ゲーム本体の時間処理は変更していない。
- 描画確認に合わせ、環境光を明示し、撮影をURP用のレンダー要求へ修正。日英の文字やボタンの重なりを目視確認。
- Unity起動ログにはライセンスアクセストークン更新エラーがあるが、有効なローカル権限でEditor起動とテストは完了した。初回の描画なしインポートでは未使用のTerrain/SpeedTreeシェーダ依存に関するログもあった。**全Unity起動ログが警告ゼロという主張はしていない。**

## 未検証・後続

- 実物キーボード/マウスによる10球以上の通し操作、UI上クリックの除外、実際の初心者の操作感・成功率。
- Windows/macOSのStandaloneビルド。検証Editorには必要なStandaloneビルドサポートが見当たらず、ビルドは行っていない。
- 別モデルPrefabへの差し替えを含む通しプレイ、Floreswaのリグ/モーション互換性・素材使用権の確認。
- 1024×768、超横長、高DPI、別OSフォントでの日英レイアウト。
- 長時間プレイ・FPS/GC/メモリのProfiler測定。初期スライスには動的生成や診断表示の一時割当がある。
- VR/Quest・安全検証、守備/走塁/試合ルール/得点、音・演出・観客用表示。

Phase 0〜1の自動検証と人によるPC操作確認は区別する。実物入力での確認などを終えるまでは、全受入条件達成とは扱わない。

## Unity起動時のエラー修正（2026-11-09）

実プロジェクトの`Logs/Editor.log`で、次の起動時エラーを確認した。

- `SearchDatabase.EnumerateAll`からの`ArgumentOutOfRangeException`。`UserSettings/Search.index`が存在せず、Play Mode復元時に既定インデックスの作成をスキップしたあと、空のデータベース一覧を参照していた。
- 既存のUnity Cloudプロジェクトへの問い合わせでHTTP 403。Cloudサービスは無効だったが、`PlayerSettings`にプロジェクトIDと組織の紐付けが残っていた。

`SearchIndexSetup`をEditor専用に追加し、Unity 6000.6では遅延初期化より先に不足する既定インデックス設定を生成する。既存の設定は上書きせず、アセットインポート用のワーカープロセスでは実行しない。設定形式は[Unity 6000.6の既定テンプレート](https://github.com/Unity-Technologies/UnityCsReference/blob/6000.6/Modules/QuickSearch/Editor/Indexing/SearchDatabaseImporter.cs)に合わせた。生成物は従来どおりGit管理対象外。

ローカルの無効なCloud紐付けを解除した。Cloud上のプロジェクト自体は変更していない。`ProjectSettings.asset`のAndroidテクスチャ形式に混入していた末尾の`i`も除去した。

起動中の実プロジェクトを閉じず、Assets・Packages・ProjectSettingsと生成キャッシュの一時コピーをUnity **6000.6.8f1 / macOS / Apple Silicon**で検証した。

| 確認 | 結果 |
|---|---|
| 最終コードのUnityコンパイル | 成功 |
| EditMode | **24/24成功**。`TestResults/StartupFix_EditMode.xml` |
| PlayMode | **2/2成功**。`TestResults/StartupFix_PlayMode.xml` |
| 検索設定の復元 | 検索インデックス設定がない状態から既定設定を自動生成 |
| 既存の検索設定の保持 | 再起動前後のSHA-256一致 |
| 対象エラー | 検証ログに検索初期化例外・Cloudプロジェクトの403・C#コンパイルエラーなし |
| 構成検査 | `python3 Tools/validate_project.py`、`git diff --check`成功 |

実プロジェクトの`UserSettings/Search.index`も復元済み。起動中のEditorには設定が読み込まれているため、**Unityの再起動で修正を反映する**。実画面での再起動後の確認は未実施。

## アーケード表示への変更（2026-11-09）

以前のアセットに合わせる制約を外し、[アーケード風の表示](ARCADE_PRESENTATION.md)へ変更した。DomainとApplicationのゲームルールは変更していない。

実プロジェクトを開いたまま、一時コピーをUnity **6000.6.8f1 / macOS / Apple Silicon**でコンパイルして検証した。専用マテリアルはUnityで生成し、`.meta`と設定参照を実プロジェクトへ反映した。

| 確認 | 結果・範囲 |
|---|---|
| Unityコンパイル | 成功 |
| EditMode | **24/24成功**。`TestResults/Arcade_EditMode.xml` |
| PlayMode | **2/2成功**。描画あり。`TestResults/Arcade_PlayMode.xml` |
| 新表示の接続 | メニューのマスコット、選手の生成、球場の結合メッシュ、専用マテリアル参照をテスト内で確認。表示に有効なColliderがないことも確認 |
| 既存のプレイループ | UIから開始→5球の打撃と結果→再挑戦→ポーズ・リセット→メニュー、仮想Space入力から接触、ポーズ中の球の停止・再開が成功 |
| 日英の描画 | メニュー・打席・投球結果・ラウンド結果、接触演出とポーズの計10枚を1600×900で撮影し、主要画面を目視確認。`TestResults/ArcadeVisuals/` |
| 見た目の修正 | 球場看板のはみ出しを修正。案内とタイミングバーを打者・打点を覆わない位置へ移動。結果時のカメラを広い俯瞰へ変更して再撮影 |
| 構成検査 | `python3 Tools/validate_project.py`と`git diff --check`成功 |

英語メニューの初回撮影では、生成直後のマテリアルが安定する前のフレームを取得した。撮影前に2フレーム待つよう変更し、最終PNGでは日英とも同じパレットで表示することを確認した。

実物キーボード・マウスでの操作感、効果音の試聴、別OS・別画面比率、Standaloneビルド、長時間のメモリ・FPS測定は未実施。これらをバッチテストやPNG確認の成功へ読み替えない。


## 打者視点と英語初期表示への変更（2026-11-09）

[打者視点・スタジアム](FIRST_PERSON_STADIUM.md)へ更新。初期表示は英語、L/言語ボタンで日本語へ切り替える。投球・打球・結果・リトライでプレイヤー原点を自動移動せず、外部の頭の位置・向きを受け取る入力口を追加した。球場は独自の芝/土の表面テクスチャ、座席・段床・ひさし、防球ネット、ダッグアウト、照明塔へ変更。

元のUnity Editorが開いているため、終了・再起動は行わず、一時コピー`/private/tmp/SoftballConnectValidation`のUnity **6000.6.8f1 / macOS / Apple Silicon**でコンパイル・テストした。新規マテリアルとmetaは元プロジェクトへ反映し、最終のC#ソースが検証コピーと一致することを確認した。

| 確認 | 結果・範囲 |
|---|---|
| Unityコンパイル | 成功。最終テストログにC#エラー/警告なし |
| EditMode | **25/25成功**。`TestResults/FirstPerson/EditMode.xml`。構えから打撃平面へ下ろす間のバット長・速度、既存の10球連続接触と境界値を確認 |
| PlayMode | **5/5成功**。描画あり。`TestResults/FirstPerson/PlayMode.xml` |
| 初期言語 | Bootstrapから英語で開始。日本語への切り替えと、メニュー/ゲーム間の選択保持を確認 |
| 打者視点 | 設定の目位置に一致。接触・打球飛行・結果・リトライ後もカメラ位置と向きが勝手に変わらないことを確認 |
| 外部の頭の姿勢 | 仮入力元を接続し、ポーズ中・結果中もHeadの位置/回転が更新され、プレイヤー原点は動かないことを確認 |
| 既存のループ | UI開始→5球→結果→再挑戦→ポーズ・リセット・メニュー、仮想Spaceによる打撃が成功 |
| 描画 | 1600×900でメニュー・打席・打球結果・ラウンド結果の日英、接触、ポーズを撮影。英語メニュー、打席、接触、日英結果を目視確認。英語のラウンド集計がカード内に収まることもテストで確認。`TestResults/FirstPerson/Visuals/` |
| 構成 | GUID/meta、Config・シーン参照、文書リンク、旧球場バックアップ一致を検査 |

最初の実プロジェクトでのバッチ起動は、起動中のUnityと同じプロジェクトを開けず終了したため、一時コピーへ切り替えた。マテリアル生成直後のフレームを撮影しないよう待機を置き、撮影用Canvasをカメラの最前面に配置して通常のOverlay表示と揃えた。構えのバットが投手を覆わない位置も画像で確認した。

**未検証**: 実物マウスの右ドラッグ操作感、プレイヤーによる見やすさと打ちやすさ、別OS/解像度、Standaloneビルド、長時間/FPS/GC、HMD・Quest実機。HMDの頭の追跡は仮入力元での接続確認であり、XR SDK・World Space UI・バットの実機入力はまだ実装していない。球場は手続き生成のプロトタイプで、写真品質の完成素材ではない。

反映確認は開いているEditorでPlayを停止し、コンパイル/インポート完了後にBootstrapから再度Playする。


## 旧アセット削除・レポート画像の確認

ユーザーの許可に基づき未使用の旧アセットを削除し、参照と生成処理を整理した。削除範囲は[整理記録](LEGACY_CLEANUP.md)を参照。旧シーンのハッシュ一致確認は初期の履歴であり、現在は孤立meta・Config・ビルドシーン参照を検査している。

一時コピーのUnity 6000.6.8f1で**EditMode 25/25、通常PlayMode 5/5、ReportCapture 1/1が成功**。結果は`TestResults/Cleanup/`に保存した。新しい画像キャプチャ共通処理を使った既存シーン完走・入力・言語・打者視点も通過。元のEditorは開いたままにして検証した。

レポート用のスタジアム全景・投球・接触・英語の開始UIを各1920×1080のPNGで保存し、4枚とも目視確認した。画像と説明は[Reports](../Reports/README.md)にまとめ、ZIPもローカル配布用に用意した。撮影用の俯瞰カメラと頭の向き以外、ゲームのシミュレーションは通常と同じ処理を使用する。実物入力・Standalone・HMDの未検証項目は引き続き残る。


## 2026-11-29 — Quest版ゲームの接続実装

- `Stadium_VR`にHMD姿勢、右手追跡バット、視線で選択するWorld Spaceメニューを追加。
- 位置合わせ、グリップによる打撃有効化、追跡喪失時の停止、リセンター後の再校正、再開時と投球開始時の判定姿勢同期を実装。
- Unity 6000.6.8f1のC#コンパイラーとプロジェクトのAndroid向け参照でApplication / Runtime / VR / Editorアセンブリのコンパイル成功。起動中UnityのログでもVRアセンブリのコンパイル・配置を確認。
- `python3 Tools/run-vr-input-tests.py`: **11項目PASS**。追跡取得・喪失・復帰、グリップ解除、補間速度、リセット、未消費の投球待ちフレーム、判定姿勢同期、既存5球ループと再挑戦を確認。
- `python3 Tools/validate_project.py`: PASS。追加/編集した実装・文書の差分空白チェック: PASS。
- **未検証**: VR版APKビルド/起動、両眼表示と頭の追跡、実物コントローラーの握り・軸・長さ・接触判定、World Space UIの見え方と選択、日本語フォント、リセンター/スリープ/追跡喪失/復帰、実機での5球・試合・走塁・得点・音、性能/FPS/GC、長時間と安全性。QuestTestの結果をStadium_VRの成功として扱わない。
- 現在の確認用Scene Listは維持。本番への切替は`Softball Connect > Quest Game > Use VR Game Scene List`を使用。

手順: [Quest版ゲームの起動・操作](QUEST_VR_GAME.md)。

## 2026-11-29 — QuestTest実機表示確認

- UnityのログでAPKビルド成功を確認（約7分52秒）。
- USBデバッグ接続とQuestへのインストールを確認。ADBから確認用アプリを起動し、QuestTest起動・OpenXRのFOCUSED状態をログで確認。
- 利用者がHMD内で「見えた」と報告。頭の追跡精度・性能の測定は未実施。
- Stadium_VRの実機動作は別途未検証。
