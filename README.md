# Sign Language Learning System (SLLS)

An interactive, visual-first **Arabic Sign Language (ArSL)** learning and assessment application built with **Unity (6000.3.29f1)** and **C#**, designed to work **100% offline**.

## Features
- **56 Arabic Sign Language Entries across 4 Categories:**
  - **Letters (30):** Real hand sign photos with hand-shape hints and Arabic descriptions.
  - **Numbers (0–9):** Clear real hand sign photos.
  - **Days of the Week (7):** Side-by-side illustration photo and cut instructional video clip.
  - **Family Members (9):** Looping silent MP4 clips (`أب، أم، ابن، ابنة، أخ، أخت، جد، جدة، أسرة`).
- **5 Interactive Quiz Modes:** Multiple-choice assessments for Letters, Numbers, Days, Family, plus a **Spell Name in Signs** challenge.
- **Native Arabic RTL Rendering:** Built-in contextual glyph shaper (`ArabicTextShaper`) and text normalizer (`ArabicSignNormalizer`) without third-party plugins.
- **Offline Progress Tracking:** Stores learned signs, quiz scores, accuracy percentage, and best streak locally via `PlayerPrefs`.

## Running the Project
1. Open this folder (`My project`) in **Unity 6000.3.29f1** (or compatible Unity 6 editor).
2. Open `Assets/Scenes/MainScene.unity` (or run `ArSL -> Setup Project (Database + MainScene)` from the top menu).
3. Press **Play**.
