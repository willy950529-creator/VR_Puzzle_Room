# VR Puzzle Room — Unity VR Controls and Interaction I (Week 11)

115-Virtual Reality 作業 10：Grab、Lever 與 XR Socket。學號 1132036。

## 開啟方式
1. Unity Hub → Add → 選這個資料夾（Unity **6000.6.8f1**；Library 不在 repo 裡，第一次開啟會自動重建）
2. 開啟場景 `Assets/Scenes/PuzzleRoom.unity`，按 Play

也可以直接匯入 repo 根目錄的 `1132036_VR_Puzzle_Room.unitypackage`。

## 場景內容
- URP、OpenXR（Oculus Touch Controller Profile）、XR Interaction Toolkit 3.7（Starter Assets、XR Interaction Simulator）
- **門**：`DoorHinge` 為門軸（右側），開門轉 120°，開／關門音效
- **拉桿 Lever**：Rigidbody + Hinge Joint（0 ~ -45°，彈簧回彈）+ XR Grab Interactable（Velocity Tracking）+ 拉桿音效 + `LeverDoorTrigger.cs`
  - 拉下拉桿 → 門打開；再拉一次 → 門關上（拉桿回彈到上方前不會重複觸發）
- **鑰匙 Key + XR Socket**：鑰匙放在 KeyStand 上，右牆的 `KeySocket`（XR Socket Interactor，黃色小球標示位置）
  - 拉桿一開始無法抓取；鑰匙插入 Socket（Select Entered）才啟用拉桿的 XR Grab Interactable，拔出（Select Exited）再鎖住

## 用模擬器試玩（不需要頭盔）
Play → Tab 切換到手 → 移到鑰匙按住 **G** 抓起 → 移到黃色小球放開（鑰匙插入）→ 移到紅色拉桿按住 **G**，滑鼠往下拉 → 門打開

## 自動測試
`Assets/Editor/PuzzlePlayCheck.cs` 會進入 Play 模式自動跑完檢查清單：

```
PASS lever can't be grabbed before the key is in the socket
PASS key snaps into the socket
PASS lever is unlocked after the key is inserted
PASS pulling the lever opens the door
PASS lever springs back up
PASS door stays open while the lever is up (no open/close loop)
PASS pulling again closes the door
PASS taking the key out locks the lever again
```
