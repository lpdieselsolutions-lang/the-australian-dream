# The Australian Dream

A 2D side-scroller (think classic Mario) about a backpacker's real life in Australia:
the good, the bad and the ugly, but mostly a love letter to this country.
Built with [Phaser 3](https://phaser.io), plain JavaScript, no build step.

## Play it

Any static web server works. From the repo folder:

```
npm start            # serves on http://localhost:8080
# or
python3 -m http.server 8080
```

Controls: arrows or WASD to move, SPACE to jump, ESC for the menu.
On phones there are on-screen buttons. Number keys on the title screen pick an unlocked chapter.

## Chapters so far

| # | Chapter | The hurdle |
|---|---------|------------|
| 1 | The Visa | Save up €500 for the Working Holiday Visa |
| 2 | From Pho to Flat Whites | Leave cheap, relaxed Vietnam, survive A$70/night Bondi |
| 3 | The Rental Hunt | Inspections, rejections, a scam, then a share house with 12 Brazilian guys |
| 4 | The Job Hunt | Print CVs, drop them at bars, get an RSA, land a trial shift |

Each chapter has hidden **memory postcards** (good, bad or ugly) that tell the real story.

## Adding a new chapter

1. Copy `src/chapters/04-the-job-hunt.js` to `src/chapters/05-your-title.js` and change `number: 5`.
2. Add `<script src="src/chapters/05-your-title.js"></script>` to `index.html` next to the others.
3. Edit the story text (`intro`, `outro`, `postcards`), the map, enemies, objects and goal.

### Map legend

Maps are built from small ASCII blocks placed side by side with `AD.map(...)`.
Short blocks sit on the bottom. Each character is one 32x32 tile.

| Char | Meaning |
|------|---------|
| `#` | ground |
| `=` | floating platform |
| `c` | coin (worth `coinValue`) |
| `M` | memory postcard (texts come from `postcards`, in order) |
| `P` | player start |
| `G` | chapter goal (`goal`) |
| `K` | checkpoint |
| lowercase letter | enemy from `enemies` |
| uppercase letter | object from `objects` (shops, houses, planes...) |

The player can jump about 4 tiles high and 5 tiles across.

### Building blocks

- **Zones** (`zones`): switch theme (`nl`, `vietnam`, `bondi`, `suburb`, `city`) part way through a level,
  slow the player down (`speed`), or drain money over time (`drain`). `separate: true` means you can only
  get there by travelling (see the flight in chapter 2).
- **Enemies**: `sprite`, `speed`, `cost` (money lost on hit), `fly`, `hitText`, `stompText`, `harmlessIf` (a flag).
- **Objects**: a `building` (drawn in code) or a `sprite`, a `label`, and an `action(api, obj)`.
- **Goal**: `check(api)` returns a reason string if the player can't finish yet, `null` if they can.
- **api**: `money(delta)`, `getMoney()`, `flag(name)`, `hasFlag(name)`, `count(name, delta)`, `getCount(name)`,
  `say(text)`, `flyTo(zoneIndex, caption)`, `remove(obj)`.

New themes and sprites live in `src/engine/backgrounds.js` and `src/engine/sprites.js`
(sprites are ASCII pixel art, so no image files are needed).
