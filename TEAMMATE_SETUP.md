# RC Sailor — Teammate Setup Instructions

## Prerequisites
- **Unity 2022.3 LTS** (or whichever version the project uses — check `ProjectSettings/ProjectVersion.txt`)
- **Git** installed
- A **Photon Fusion App ID** (get one free at https://dashboard.photonengine.com)

## Steps

### 1. Clone the repo and switch to the branch
```
git clone https://github.com/RHub111/RC_Sailor.git
cd RC_Sailor
git checkout batch3-multiplayer
```

### 2. Open in Unity
- Open Unity Hub → Add → select the `RC_Sailor` folder
- Let Unity import everything (this may take a few minutes since Photon Fusion is included)

### 3. Set up the Photon App ID
- In Unity: go to **Fusion → Fusion Hub** (top menu)
- Paste your Photon Fusion App ID (must match the same app as the host player)

### 4. Run the setup scripts
- Go to **RC Sailor → Setup Batch 3 Multiplayer** (top menu) — sets up scene objects
- Go to **RC Sailor → Create Networked Boat Prefab** (top menu) — creates the networked boat
- After both run, select **"Rule Engine"** in the Hierarchy and add these components manually:
  - `NetworkObject`
  - `RuleEngine`
- **Save the scene** (Ctrl+S)

### 5. Test multiplayer
- One player clicks **Host** in the lobby
- The other player enters the same room name and clicks **Join**
- Both players should see each other's boats

## Controls

| Action | Keyboard | Xbox Controller |
|--------|----------|-----------------|
| Steer | A / D | Right Stick left/right |
| Trim sails | W / S | Left Stick up/down |
| Menu select | Mouse click | A button |

## Troubleshooting
- Check the **Console** for errors (Window → Console)
- Make sure both players are using the **same Photon App ID**
- Make sure the **RaceScene** is the active scene
