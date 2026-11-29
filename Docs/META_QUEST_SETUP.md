# Meta Quest セットアップ手順

更新日: 2026-11-29。対象: Softball Connect / Unity **6000.6.8f1**。

MacからUSB接続したQuestへAPKをビルドし、Quest単体で実行する開発手順です。機種は未確定のため、作業時に機種・OSバージョンを記録してください。WindowsでのQuest LinkによるPCVRは別経路です。

## 1. 現在の対応状況

PC版に加えて、VR専用の`Stadium_VR`シーンを追加しています。
XR Plug-in ManagementとOpenXRは導入済みです。QuestTestは接続・表示確認用、
Stadium_VRは既存ゲームへHMD視点・右手のバット入力・World Spaceメニューを接続するシーンです。
[Quest版ゲームの起動・操作](QUEST_VR_GAME.md)を参照してください。

**設定やコンパイルの成功は、実機での動作確認とは別です。**
本書の手順は環境の再構築用でもあります。既に導入済みのパッケージを重複追加せず、
現状の設定を確認して不足している箇所だけ適用してください。Quest実機でのゲーム表示・操作・性能は未検証です。

## 2. 用意するもの

- Meta Quest本体、対応コントローラー、データ通信対応USBケーブル。
- 本体の初期設定に使うMetaアカウントとMeta Horizonスマートフォンアプリ。
- Unity HubとUnity **6000.6.8f1**。別バージョンへ更新しない。
- Unity HubのInstallsから対象EditorのAdd modulesを開き、**Android Build Support / Android SDK & NDK Tools / OpenJDK**を追加。
- 任意でMetaの開発者用Hub。製品名・画面は更新されるため、[Meta公式セットアップ](https://developers.meta.com/vr/documentation/unity/unity-project-setup/)の配布案内を確認。

既存プロジェクトは`I-project`を開きます。新規テンプレートで置き換えないでください。Packages・ProjectSettings・シーンの編集は[開発ルール](DEVELOPMENT_RULES.md)に従い、対象と担当を共有して別PRで進めます。

## 3. Questを開発用に接続する

1. 本体の初期設定、コントローラーのペアリング、プレイエリア設定を完了する。
2. [MetaのDevice Setup](https://developers.meta.com/vr/documentation/native/android/mobile-device-setup/)に従って開発者登録・組織設定・必要な認証を済ませる。
3. ペアリングしたMeta Horizonアプリの対象デバイス設定、または公式開発者用Hubから**Developer Mode**を有効にする。項目が出ない場合はアカウント・組織の認証状態を確認する。
4. QuestとMacをUSBで接続し、HMD内の**USBデバッグを許可**する。ファイル転送の許可とは別。
5. 開発者用Hubのデバイス一覧、または`adb devices`で接続を確認する。

`adb`はUnityが導入したAndroid SDKの`platform-tools`にあります。SDKの場所はUnityのPreferences > External Toolsで確認します。PATHが未設定なら、そのフォルダの`adb`を絶対パスで実行します。

```bash
adb devices
```

対象のシリアル番号の右側が`device`なら接続できています。`unauthorized`ならHMD内の許可を確認、表示されなければケーブル・USBポート・開発者モードを確認します。

## 4. Unityのビルド・XR設定

Unity公式の[Meta Quest Build Profile](https://docs.unity.com/en-us/engine/6000.3/manual/xr/configuring-project-for/meta-quest-develop/build-profile)とMeta公式の[手動セットアップ](https://developers.meta.com/vr/documentation/unity/unity-tutorial-hello-world-manual-steps/)を参照してください。以下は本プロジェクトへの適用手順です。パッケージのバージョンはEditorとの互換性を確認して選び、採用値をPRへ記録します。

1. **File > Build Profiles**でMeta Quest用プロファイルを追加し、Enable Platform / Switch Platformを実行する。Android Build Supportがない場合は先にHubで追加する。
2. 必要なOpenXRのインストールを許可する。Meta QuestプロファイルではOpenXRが必須パッケージとして導入されます。
3. **Edit > Project Settings > XR Plug-in Management**で、Android / Meta Quest側の**OpenXR**を有効にする。表示されるOpenXR設定でQuest向けのFeature Groupとコントローラー用Interaction Profileを確認する。名称は導入バージョンに従う。
4. **Project Validation**のエラーを解消する。自動修正は対象設定を確認してから適用し、PC側の設定への影響も差分で確認する。
5. Player設定で**IL2CPP / ARM64**を確認し、アプリ固有のPackage Nameを設定する（例: `com.yourteam.softballconnect`。チームの実値に置換）。Minimum / Target APIは導入したSDKの要件とValidationに合わせる。既存のMinimum API 26をそのまま採用できるとは限らない。
6. Graphics API・描画方式は導入OpenXRの対応条件に合わせる。初回はValidationで成立する構成を使い、実機確認前に最適化をまとめて加えない。
7. XR Interaction Toolkitを使う場合は互換版を追加し、必要なStarter AssetsとInput Actionsを導入・有効化する。Meta固有機能が必要になった段階でMeta XR SDK等の追加を検討する。

Meta公式はOpenXRを推奨し、Oculus XR Pluginを非推奨としています。古いチュートリアルを理由に両方のXR providerを有効にしないでください。今回はスタンドアロンを対象とし、PCのStandalone側のXR有効化は別途判断します。

`Packages/manifest.json`と`packages-lock.json`はセットで管理し、導入により生成されたAssetsと`.meta`、必要なProjectSettingsも確認します。SDK・NDK・JDKはまずUnity同梱版を使用します。

## 5. 最小シーンをビルドして確認する

1. ゲーム本体とは別にXR確認用シーンを作る。
2. 導入パッケージの手順に従いXR Origin、追跡カメラ、左右コントローラー、床と目印を配置する。シーン内の有効なCameraとAudioListenerの重複を避ける。
3. 床基準のTracking Originと身長を確認する。床基準なら目の高さをさらに加算しない。
4. Build ProfileのScene Listへ確認用シーンを登録し、初回起動シーンにする。
5. USB接続したQuestをRun Deviceへ選択し、ローカル開発用APKとして**Build And Run**する。ログ調査が必要ならDevelopment Buildを有効にする。
6. HMDで両眼表示、頭の回転・移動、床の高さ、左右コントローラー、ボタン入力を確認する。

PCでPlayできることとQuestで動くことは別の確認です。この段階ではゲーム本体の打撃成功を完了条件にしません。

### 作成済みの確認用シーンを使う

`Assets/_SoftballConnect/Scenes/QuestTest.unity`を開きます。メニューの
**Softball Connect > Quest Test > Open Test Scene**からも開けます。
床・グリッド・正面の緑の柱・左の青い箱・右のオレンジの箱を配置済みです。
`QuestTestRig`がPlay開始時にXR OriginとInput SystemのTracked Pose Driverを接続します。
Floorモードを要求し、HMDの位置・回転・追跡状態を入力します。
カメラの初期高さ1.6mはEditorプレビュー用で、追跡開始後は実測姿勢で更新されます。

共有Scene ListはQuestTestのみ有効にしています。独自のScene Listを持つBuild Profileの場合は
**Use Test Scene List**メニューを実行して、そのアクティブプロファイルに適用してください。
Run DeviceでQuest 3を選んでBuild And Runします。Quest向けOpenXR機能とProject Validationは別途確認が必要です。
PC版へ戻す場合は**Restore PC Scene List**メニューを実行します。

実機では緑が正面、青が左、オレンジが右に見えること、頭を動かすと視点が追従すること、
床が実際の床の高さに見えることを確認します。コントローラー表示・入力・ゲーム本体はこのシーンの対象外です。
シーン作成時点ではUnityコンパイル・APKビルド・実機表示は未検証です。

## 6. このゲームへの接続と確認項目

次の表はPC版からVRへ移行する際の確認事項です。これらを接続したVR専用の起動経路を
`QuestGameBootstrap`に追加しています。実装と残る実機確認は[Quest版ゲーム](QUEST_VR_GAME.md)を参照してください。


| 対象 | 必要な対応 |
|---|---|
| カメラ・頭の追跡 | `PlayerViewRig`は実行時にCameraと`DesktopHeadPoseSource`を生成する。XR Originを置くだけでは二重化するため、PC/XRの生成経路を分ける。`IHeadPoseSource`を使う場合はOrigin相対の姿勢へ変換し、同じTransformをXR追跡と`Present()`の両方から更新しない |
| バット入力 | `IBatInputSource`実装を追加し、追跡した握り・先端位置、速度、スイング状態を`BatInputFrame`へ変換する。ゲーム座標への変換、左右の手、トラッキング喪失とResetを扱う |
| 入力の接続 | `GameSessionController`へXR入力を渡す生成経路を設ける。Domain/ApplicationからXR SDKへ依存させない |
| 位置合わせ | 打席原点、床の高さ、正面方向、バットの長さ・握りオフセットを校正する。リセンター後も確認する |
| UI | 開始・次球・再挑戦・ポーズ・言語切替・走塁をコントローラーで操作可能にする。World Space UIと必要なXR UI入力を用意する |
| 描画 | `Assets/Settings/Mobile_RPAsset.asset`はQuest検証済みではない。実機で描画負荷・フレーム時間・GC・球の見やすさを測定する |

詳細は[アーキテクチャ](ARCHITECTURE.md)、[打者視点](FIRST_PERSON_STADIUM.md)、[マスター仕様](SOFTBALL_GAME_MASTER_SPEC.md)を参照。実バットは安全検証まで使わず、初回はコントローラー単体で小さな動作から確認します。打球に合わせてHMDカメラやプレイヤー原点を自動移動させません。

## 7. よくある問題

| 症状 | 確認すること |
|---|---|
| Meta Questを選択できない | 対象EditorのAndroidモジュール、Build Profileの導入状態 |
| Run Deviceに出ない | `adb devices`、USBデバッグ許可、データ対応ケーブル |
| SDK / NDK / Javaエラー | External ToolsのUnity同梱ツール設定、対象Editorのモジュール |
| インストール時に署名不一致 | 同じPackage Nameの別署名アプリがないか。削除すると保存データも失われるため先に確認する |
| 平面画面になる・追跡しない | Android側OpenXR有効化、起動シーン、XR Origin、XR初期化ログ |
| 視点が跳ぶ・高さが不自然 | Camera重複、DesktopHeadPoseSourceとの競合、床基準と目の高さの二重加算 |
| コントローラーやUIが反応しない | Interaction Profile、Input Actions、XR UI用EventSystem・入力設定 |
| 黒画面・低フレームレート | Playerログ、対応Graphics API、URP設定、シェーダー、負荷を最小シーンと比較 |

## 8. 完了時に残す記録

- Quest機種 / OS、PCのOS、Unityと導入パッケージのバージョン。
- Build Profile、Package Name、APIレベル、Graphics API、ビルド結果。
- 両眼表示・頭と手の追跡・UI・打撃・次球・再挑戦・リセンターの実機結果。
- フレーム時間などの測定値、問題と再現条件、未検証項目。

実機結果は[検証記録](VALIDATION.md)へ追記します。パッケージ・VR実装の現状は第1節とQuest版ゲーム文書を参照し、実機未検証項目を残してください。
