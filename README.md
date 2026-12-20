# The Australian Dream

A 2D pixel-art platformer about moving to Australia as a migrant: the visa, the savings, the goodbyes, and everything after.
Storytelling first, a love letter to Australia. Linear levels, walk left to right.

## Play it

1. Open the `AustralianDream` folder in Unity 6 (6000.7.1f1 or newer).
2. Open the scene `Assets/_Game/Scenes/Game2D.unity` and press Play.

Controls: A/D or arrows to walk, Space to jump (hold for higher), E to use shops and doors, Esc to pause.
A gamepad works too.

## Where things live

| What | Where |
| --- | --- |
| Chapters (story cards, map, hurdles, shops, postcards) | `AustralianDream/Assets/_Game/Resources/Chapters/*.json` |
| Pixel art | `AustralianDream/Assets/_Game/Resources/Sprites` and `Backgrounds` |
| Game code | `AustralianDream/Assets/_Game/Scripts` |
| Concept art | `Concept Art/` |
| The first browser prototype (Phaser) | `phaser-prototype/` |

### Adding or editing a chapter

Each chapter is one JSON file. The map is drawn with characters, one character per tile:

```
#  ground            =  floating platform     c  coin
M  memory postcard   K  checkpoint            P  start
G  chapter goal      a-z  a hurdle            A-Z  a shop or thing
```

Blocks in `blocks` are glued left to right, bottom-aligned. Postcards are filled in order from `postcards`.
