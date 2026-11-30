# Quest版の打撃ゲーム

`Assets/_SoftballConnect/Scenes/Stadium_VR.unity`はゲーム本体をQuestへ接続するVR専用シーンです。
投球・打撃判定・5球のラウンド・練習/試合・走塁・得点・音は既存の実装を使います。
PC版のシーンとは別の起動経路です。実機での視認性・操作感・安全性・性能は未検証で、完成版の品質を保証する段階ではありません。

利用者向けの手順は[VR版操作ガイド](VR_CONTROLS.md)を参照してください。

## 起動

1. Unityのコンパイル完了を待ち、Play中なら停止。
2. **Softball Connect > Quest Game > Open VR Game Scene**。
3. **Softball Connect > Quest Game > Use VR Game Scene List**。
   - アクティブなビルド対象のScene Listを`Stadium_VR`だけに切り替えます。
   - Android側のMeta Quest SupportとTouch Plus Controller Profileを有効化します。
4. Build ProfilesでMeta Questを有効・アクティブにし、Project Validationのエラーを解消。
5. Run DeviceにQuest 3を選び、Build And Run。保存例: `Builds/SoftballVR.apk`。

確認用QuestTestへの切替は**Quest Test > Use Test Scene List**、PC版への切替は
**Quest Test > Restore PC Scene List**を使います。作成時点では確認用ビルドのScene Listを変更していません。
同じPackage Name/署名を使う場合、QuestTestと本番用APKは同じアプリの更新としてインストールされます。

## 操作

初回は一時停止状態です。床・HMD・右手の追跡が成立するまで開始できません。
実バットを使わず、ストラップを装着したコントローラー単体で確認してください。

| 操作 | 方法 |
|---|---|
| メニュー選択 | 項目へ視線を向け、右トリガーまたは右A。黄色の点が視線位置 |
| 位置合わせ | 大きな緑のALIGN POSITION / 位置合わせボタン。HMDの現在位置を打席へ合わせ、現在の正面を投手方向にする |
| 開始・再開 | START / RESUME。位置合わせ後に選択 |
| 打撃 | **右グリップを握りながらコントローラーを振る**。握っている間の実際のバット位置で判定 |
| 一時停止 | 右B。メニューを現在の正面へ呼び出します。再開は大きなボタンで操作 |
| 次球・再挑戦 | 結果メニューのNEXT / PLAY AGAIN |
| 最初から | RESTART。その後START / RESUME |
| 練習・試合 | 一時停止中またはラウンド終了時にMODEを選択。位置合わせからやり直す |
| 練習球種 | 準備・結果・ラウンド終了時にPITCHを選択 |
| 走塁 | 試合の走塁中に右Aを長押し |
| 言語 | LANGUAGEで英語/日本語を切替。Android上の日本語フォント表示は実機確認が必要 |

メニューはWorld Space Canvasです。通常の投球中は隠れ、結果や一時停止時に表示されます。投球中は横の小さなパネルに操作と成績を表示します。
打球によるHMDや原点の自動移動はありません。床基準の高さを使用し、PC用の固定の目の高さを加算しません。
HMD/右手の追跡喪失、装着解除が取得できた場合、アプリのフォーカス喪失で一時停止し、自動再開しません。
Tracking Origin更新（リセンター等）では位置合わせを無効化します。位置合わせ後に明示的に再開します。
システムイベントの実機での発生条件は確認が必要です。

## 調整と実装

- `QuestGameBootstrap.Config`は既存のDefaultGameConfigを参照。投球速度・バット長などはその実行時コピーを使用。
- `BatDirection`はコントローラーのローカル+Zが既定。メニューから前向き / 後ろ向き / 上向きを切り替えられます。握りから先端へ向かう軸を調整できます。
- `GripOffset`はコントローラーのローカル座標での握り位置補正（m）。実機の握り方に合わせて調整。
- 追跡バットは`QuestBatInputSource`が`BatInputFrame`へ変換します。描画フレーム間の位置を固定シミュレーションステップへ補間します。
- 握りを離すと打撃無効。追跡獲得・復帰時は差分速度をリセットし、再開時は`SynchronizeInputPose()`で判定の前回姿勢を同期します。
- `QuestHeadPoseSource`を既存の`IHeadPoseSource`へ接続し、描画直前にもHMD姿勢を反映します。
- VR表示は`StadiumView.PresentTrackedBat`で、ポーズ中や準備中も追跡したバット姿勢に追従します。
- Domain/ApplicationはXRやUnityへ依存しません。VR用UI・入力・起動は独立した`SoftballConnect.VR`アセンブリです。

## 検証

```bash
python3 Tools/validate_project.py
python3 Tools/run-vr-input-tests.py
```

後者はUnity同梱.NET SDKまたは.NET 8 SDKで動きます。NuGetの外部パッケージを使わず、
追跡開始/喪失/復帰、グリップ解除、固定ステップへの補間、リセット、判定姿勢の再同期、
既存の5球ループと再挑戦を確認します。HMDの描画やコントローラー実物入力を代替するテストではありません。

実機では位置合わせ・バット軸/長さ・接触判定・メニュー・右Bの停止/再開・次球・練習/試合切替・走塁・得点・音・言語を確認してください。
さらにトラッキング喪失と復帰、スリープ/装着解除、Metaメニューへの移動と復帰、リセンター、長時間プレイとフレーム時間を確認します。
既存の球場全体を描画するため、Quest向けのLOD・影・描画負荷調整は測定後に行います。
