// Procedural pixel art. No image files needed: every sprite is an ASCII grid
// plus a palette, drawn at 2x scale into a texture at boot.
AD.Sprites = (function () {
  const S = 2; // pixel scale

  function pixel(scene, key, rows, palette, scale = S) {
    if (scene.textures.exists(key)) return;
    const w = Math.max(...rows.map(r => r.length));
    const g = scene.make.graphics({ x: 0, y: 0, add: false });
    rows.forEach((row, y) => {
      for (let x = 0; x < row.length; x++) {
        const c = palette[row[x]];
        if (c === undefined || c === null) continue;
        g.fillStyle(c, 1);
        g.fillRect(x * scale, y * scale, scale, scale);
      }
    });
    g.generateTexture(key, w * scale, rows.length * scale);
    g.destroy();
  }

  // ---------- Player: backpacker ----------
  const playerPal = {
    h: 0x6b4a2b, f: 0xf1c27d, e: 0x222222, t: 0xf26b3a, b: 0x2d6a4f,
    s: 0x1d3557, p: 0x3a5a99, k: 0x333333, w: 0xffffff
  };
  const playerA = [
    '....hhhhh...',
    '...hhhhhhh..',
    '...hffffff..',
    '...ffefefe..',
    '...ffffff...',
    '....fwwf....',
    '...bbtttt...',
    '..bbbtttttf.',
    '..bbbttttt..',
    '..bbbttttt..',
    '...bbttttt..',
    '....ssssss..',
    '....pp..pp..',
    '....pp..pp..',
    '....pp..pp..',
    '...kkk..kkk.'
  ];
  const playerB = playerA.slice(0, 12).concat([
    '....pp.pp...',
    '...pp...pp..',
    '..pp.....pp.',
    '.kkk.....kkk'
  ]);

  // ---------- Enemies ----------
  const enemies = {
    scooter: {
      pal: { r: 0xd62828, k: 0x222222, g: 0xaaaaaa, f: 0xf1c27d, y: 0xf4d35e, h: 0x2a9d8f },
      rows: [
        '.......hh......',
        '......hhhh.....',
        '......ffff.....',
        '.......rr......',
        '......rrrr.....',
        '.....rrrrrr..g.',
        'g...rrrrrrrrgg.',
        'gyrrrrrrrrrrr..',
        '.rrrrrrrrrrrr..',
        '..kkk.....kkk..',
        '.kkgkk...kkgkk.',
        '..kkk.....kkk..'
      ]
    },
    jogger: { // activewear crowd
      pal: { h: 0xf4d35e, f: 0xf1c27d, e: 0x222222, p: 0xff5fa2, b: 0x111111, w: 0xffffff, c: 0x7bdff2 },
      rows: [
        '...hhhhh...',
        '..hhhhhhh..',
        '..cccccc...',
        '..ffefef...',
        '..ffffff...',
        '...ffff....',
        '..pppppp...',
        '.fpppppp.f.',
        '..pppppp...',
        '..bbbbbb...',
        '..bb..bb...',
        '..bb..bb...',
        '..bb..bb...',
        '.www..www..'
      ]
    },
    ibis: { // bin chicken
      pal: { w: 0xf2f2f2, k: 0x1a1a1a, g: 0x777777 },
      rows: [
        '.kk.........',
        'kkkk........',
        'k..kkk......',
        'k....k......',
        'k....kww....',
        '.....wwwwww.',
        '....wwwwwwkk',
        '....wwwwwwk.',
        '.....wwwww..',
        '......k.k...',
        '......k.k...',
        '.....kk.kk..'
      ]
    },
    agent: { // real estate agent
      pal: { h: 0x2b2b2b, f: 0xf1c27d, e: 0x222222, s: 0x264653, w: 0xffffff, r: 0xe63946, c: 0xc8a165, k: 0x111111 },
      rows: [
        '...hhhh....',
        '..hhhhhh...',
        '..ffffff...',
        '..fefeff...',
        '..ffffff...',
        '...ffff....',
        '..sswrss...',
        '.ssswrsscc.',
        '.ssswrsscc.',
        '.ssssssscc.',
        '..ssssss...',
        '..ss..ss...',
        '..ss..ss...',
        '.kkk..kkk..'
      ]
    },
    bill: { // walking bill / tax letter
      pal: { w: 0xfdfdfd, r: 0xc1121f, k: 0x222222, e: 0x111111 },
      rows: [
        'rrrrrrrrrrrr',
        'rwwwwwwwwwwr',
        'rwrrwwwwrrwr',
        'rwwwrwwrwwwr',
        'rwwwwrrwwwwr',
        'rwewwwwwwewr',
        'rwwwwwwwwwwr',
        'rwwkkkkkkwwr',
        'rrrrrrrrrrrr',
        '..kk....kk..',
        '.kkk....kkk.'
      ]
    },
    paper: { // flying form
      pal: { w: 0xffffff, g: 0x9aa5b1, r: 0xe63946 },
      rows: [
        'wwwwwwwww...',
        'wgggggggww..',
        'wwwwwwwwwww.',
        'wgggggwwwwww',
        'wwwwwwwwwwww',
        'wggggggggww.',
        'wwwwwwwwwww.',
        'wrrrrwwwwww.',
        'wwwwwwwwwww.'
      ]
    },
    seagull: {
      pal: { w: 0xffffff, g: 0xb0b7c0, y: 0xf4a261, k: 0x111111 },
      rows: [
        'gg..........gg',
        '.ggg......ggg.',
        '..gggw..wggg..',
        '....wwwwww....',
        '...wwwwwwkyy..',
        '....wwwwww....'
      ]
    },
    email: { // rejection email
      pal: { w: 0xf8f9fa, b: 0x4361ee, r: 0xe63946 },
      rows: [
        'bbbbbbbbbbbbb',
        'bwbwwwwwwwbwb',
        'bwwbwwwwwbwwb',
        'bwwwbwwwbwwwb',
        'bwwwwbwbwwwwb',
        'bwwwwwbwwwwrb',
        'bwwwwwwwwwrrb',
        'bbbbbbbbbbbbb'
      ]
    }
  };

  // ---------- Items ----------
  const postcard = {
    pal: { w: 0xfff8e7, o: 0xe76f51, b: 0x2a9d8f, y: 0xf4d35e, k: 0x6c584c },
    rows: [
      'kkkkkkkkkkkk',
      'kyyyyyyyyyok',
      'kyyyoooyyyyk',
      'kbbbbbbbbbbk',
      'kbbwbbbbwbbk',
      'kbbbbbbbbbbk',
      'kkkkkkkkkkkk'
    ]
  };

  function coin(scene, key, symbol, color) {
    if (scene.textures.exists(key)) return;
    const c = scene.textures.createCanvas(key, 22, 22);
    const ctx = c.getContext();
    ctx.fillStyle = '#b8860b'; ctx.beginPath(); ctx.arc(11, 11, 10, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = color; ctx.beginPath(); ctx.arc(11, 11, 8, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#7a5300'; ctx.font = 'bold 12px monospace'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.fillText(symbol, 11, 12);
    c.refresh();
  }

  // Tiles: top tile and fill tile, per theme colours
  function tiles(scene, theme) {
    const T = AD.TILE;
    const topKey = 'tile_top_' + theme.name, fillKey = 'tile_fill_' + theme.name, platKey = 'tile_plat_' + theme.name;
    if (!scene.textures.exists(topKey)) {
      let g = scene.make.graphics({ add: false });
      g.fillStyle(theme.ground, 1); g.fillRect(0, 0, T, T);
      g.fillStyle(theme.groundTop, 1); g.fillRect(0, 0, T, 8);
      g.fillStyle(theme.groundSpeck, 1);
      [[4, 14], [18, 20], [26, 12], [10, 26]].forEach(([x, y]) => g.fillRect(x, y, 4, 4));
      g.generateTexture(topKey, T, T); g.destroy();

      g = scene.make.graphics({ add: false });
      g.fillStyle(theme.ground, 1); g.fillRect(0, 0, T, T);
      g.fillStyle(theme.groundSpeck, 1);
      [[6, 6], [20, 16], [12, 24], [26, 4]].forEach(([x, y]) => g.fillRect(x, y, 4, 4));
      g.generateTexture(fillKey, T, T); g.destroy();

      g = scene.make.graphics({ add: false });
      g.fillStyle(theme.platform, 1); g.fillRect(0, 0, T, T);
      g.fillStyle(theme.platformLine, 1);
      g.fillRect(0, 0, T, 3); g.fillRect(0, 15, T, 2); g.fillRect(15, 0, 2, 15); g.fillRect(7, 17, 2, 15); g.fillRect(23, 17, 2, 15);
      g.generateTexture(platKey, T, T); g.destroy();
    }
    return { top: topKey, fill: fillKey, plat: platKey };
  }

  // Generic building for goals and story objects.
  // opts: w,h (px), wall, roof, door, window, accent, style ('flat'|'pitched'|'shop')
  function building(scene, key, o) {
    if (scene.textures.exists(key)) return;
    const g = scene.make.graphics({ add: false });
    const roofH = o.style === 'pitched' ? 28 : 10;
    const W = o.w, H = o.h;
    g.fillStyle(o.wall, 1); g.fillRect(4, roofH, W - 8, H - roofH);
    g.fillStyle(o.roof, 1);
    if (o.style === 'pitched') g.fillTriangle(0, roofH, W / 2, 0, W, roofH);
    else g.fillRect(0, 0, W, roofH);
    if (o.style === 'shop') { // awning stripes
      for (let x = 0; x < W; x += 12) { g.fillStyle(x % 24 ? o.accent : 0xffffff, 1); g.fillRect(x, roofH, 12, 10); }
    }
    // windows
    g.fillStyle(o.window, 1);
    const rows = Math.max(1, Math.floor((H - roofH - 50) / 30));
    for (let r = 0; r < rows; r++) {
      for (let x = 14; x < W - 30; x += 28) g.fillRect(x, roofH + 18 + r * 30, 16, 16);
    }
    // door
    g.fillStyle(o.door, 1); g.fillRect(W - 30, H - 40, 20, 40);
    g.fillStyle(0xf4d35e, 1); g.fillRect(W - 15, H - 22, 3, 3);
    g.generateTexture(key, W, H); g.destroy();
  }

  function plane(scene) {
    if (scene.textures.exists('plane')) return;
    const g = scene.make.graphics({ add: false });
    g.fillStyle(0xffffff, 1); g.fillRoundedRect(0, 22, 150, 26, 12);
    g.fillStyle(0xe63946, 1); g.fillTriangle(118, 22, 145, 0, 150, 28);
    g.fillStyle(0xdddddd, 1); g.fillTriangle(50, 36, 95, 36, 60, 70);
    g.fillStyle(0x457b9d, 1); for (let x = 18; x < 110; x += 12) g.fillRect(x, 28, 7, 7);
    g.fillStyle(0xe63946, 1); g.fillRect(0, 40, 150, 3);
    g.generateTexture('plane', 152, 72); g.destroy();
  }

  function bootAll(scene) {
    pixel(scene, 'player_a', playerA, playerPal);
    pixel(scene, 'player_b', playerB, playerPal);
    Object.keys(enemies).forEach(k => pixel(scene, 'enemy_' + k, enemies[k].rows, enemies[k].pal));
    pixel(scene, 'postcard', postcard.rows, postcard.pal);
    coin(scene, 'coin_EUR', '€', '#ffd23f');
    coin(scene, 'coin_AUD', '$', '#ffd23f');
    plane(scene);
    // generic particle dot
    const g = scene.make.graphics({ add: false });
    g.fillStyle(0xffffff, 1); g.fillRect(0, 0, 2, 8); g.generateTexture('raindrop', 2, 8);
    g.clear(); g.fillStyle(0xffffff, 1); g.fillCircle(3, 3, 3); g.generateTexture('dot', 6, 6);
    g.destroy();
  }

  return { pixel, coin, tiles, building, bootAll };
})();
