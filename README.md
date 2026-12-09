# VR Puzzle Room

115-Virtual Reality。學號 1132036。
- Week 11：Grab、Lever 與 XR Socket（作業 10）
- **Week 13：UI & Dialogue System with NPC（VR介面與任務流程整合）** ← 最新

## Week 13：UI & Dialogue System with NPC
- **Part 1 Welcome Panel**：`WelcomeCanvas`（XR UI Canvas，World Space + Tracked Device Graphic Raycaster）在左牆，深藍圓角底（UISprite Sliced）+ 天藍 Outline，標題、玩法說明，**Got it!** 按鈕（On Click → `WelcomeCanvas.SetActive(false)`）
- **Part 2 Dialogue System**：`DialogueCanvas` 掛老師的 `Assets/Scripts/DialogueManager.cs`
  - `DialoguePanel`（SpeakerTag / SpeakerText / DialogueText / NextButton）+ 面板外的 `TalkButton`
  - 逐字打字效果（0.03 秒／字）；打字中按 Next = 直接顯示整句；最後一句按鈕變 **Close**；關閉後出現 **Talk to the Guide**，按下重新開始
  - 按鈕顏色：Normal 白、Highlighted 天藍、Pressed 綠；EventSystem 只留 XR UI Input Module
- **Part 3 NPC**：Mixamo 角色 **Remy** + **Talking（General Conversation）** 動畫（FBX Binary、With Skin、30 fps），`Assets/NPC/NPC.fbx`：Rig = Humanoid、Loop Time、貼圖 Extract 到 `Assets/NPC/Textures`、`NPC_Animator` 預設狀態播 Talking；站在對話框正後方、面向玩家

試玩：Play → Tab 切到控制器 → 射線指到按鈕（變藍）→ **滑鼠左鍵**（不是 G）。

自動測試 `Assets/Editor/Week13PlayCheck.cs`（要開視窗執行，不能 batchmode）：

```
PASS Welcome panel is shown on Play
PASS dialogue opens on Play
PASS Talk to the Guide is hidden while talking
PASS text types itself
PASS WelcomeCanvas / DialogueCanvas are world-space with a Tracked Device Graphic Raycaster (ray can click them)
PASS EventSystem has only the XR UI Input Module
PASS NPC stands on the floor and plays its animation
PASS line 1 finished typing
PASS clicking Next while typing shows the whole line
PASS last line: button says Close, panel still open
PASS Close hides the dialogue
PASS Talk to the Guide comes back
PASS Got it! closes the Welcome panel
PASS Talk to the Guide starts the dialogue again
```

Week 13 的 unitypackage：repo 根目錄 `1132036_VR_Puzzle_Room_Week13.unitypackage`。

場景是用 `Assets/Editor/BuildWeek13.cs` 產生的（可重跑；放入 `Assets/NPC/NPC.fbx` 後重跑會自動設定並擺好 NPC）。

---

## Week 11：Grab、Lever 與 XR Socket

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
