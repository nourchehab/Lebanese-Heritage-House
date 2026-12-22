# The Key of Assem Salam — Lebanese Heritage House

A first-person exploration game set in Assem Salam's former house in Zoqaq el-Blat, Beirut. It was built in Unity by the AUB team as part of the UNESCO project on digitalizing cultural heritage. The courtyard, rooms and objects are photogrammetry scans of the real house.

### ▶ Play it in your browser: **https://nourchehab.github.io/Lebanese-Heritage-House/**

Use a computer with Chrome or Edge, a keyboard and a mouse. The game is the full-quality build, so the first load is about 450 MB.

## The game

The guardian of the house gives you one hour to find the key Assem Salam left behind. To find it you explore three areas and uncover six hidden objects. Each object teaches you something about Beirut, the architecture of the house, or the life of its last owner.

- **Courtyard**: the guardian's introduction, the fountain and the carved stone panel. Finding the panel plays a film on Beirut's history.
- **Connecting room**: the architecture of the house, the oculus puzzle and the rakweh.
- **Main hall**: the coin flip, the calendar (which plays a film on the civil war), the heater and a record player with oud music.
- **Mini-games**: the oculus (3 levels), the rakweh, the coin flip and the calendar.
- A 60-minute countdown, clues, sound effects and ambience, two cutscenes, and win and lose endings.

## Controls

| Key | Action |
| --- | --- |
| W A S D | Walk |
| Shift | Walk faster |
| Mouse | Look |
| Click or E | Interact |
| Esc | Pause / free the cursor |

## Opening the project

1. Install **Unity 6000.4.7f1** (Unity 6.4) with Unity Hub. Large files are stored with Git LFS, so install [Git LFS](https://git-lfs.com) before cloning.
2. Clone the repository, then in Unity Hub choose **Add → Add project from disk** and select the folder.
3. Open `Assets/Scenes/HeritageGame.unity` and press Play.

To rebuild the scene from the scripts, use **Heritage → 2. Build Game Scene**.

## Making the web version

1. Install the **Web Build Support** module for Unity 6000.4.7f1 in Unity Hub.
2. Run **Heritage → 4. Build Web Version**. It builds into `WebBuild/` and streams the two films from `WebVideos/`.
3. Run **Heritage → 5. Split Web Build For GitHub**. This cuts the game data into parts under GitHub's 100 MB limit. The page in `WebBuild/index.html` joins them again in the browser.
4. Publish the contents of `WebBuild/` to the `gh-pages` branch.
5. Run **Heritage → 6. Switch Back To PC** to return the editor to the Windows platform.

## Project layout

```
Assets/
  Courtyard/       courtyard scan, trees, fountain
  ConnectingRoom/  connecting room model and textures
  MainHall/        main hall scan, cleaned-up doors, windows and walls, effects
  Guard/           the guardian character, animations and voice lines
  Props/           hidden objects and furniture
  Cutscenes/       the two films
  Resources/       sounds, music and game settings
  Scripts/         gameplay code
  Editor/          scene builders and build tools (the Heritage menu)
  Scenes/          HeritageGame.unity
WebVideos/         smaller copies of the films for the web build
```

AUB × UNESCO — Digitalization of Cultural Heritage.
