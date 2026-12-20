// Visual themes. A theme = tile colours + sky + a function that draws parallax
// scenery for a stretch of the level. Add a new theme here to give a new
// chapter (or zone) its own look.
AD.Themes = (function () {
  const rnd = (seed => () => (seed = (seed * 16807) % 2147483647) / 2147483647)(42);
  const pick = arr => arr[Math.floor(rnd() * arr.length)];

  // helper: add a graphics layer at a parallax factor
  function layer(scene, f, depth) {
    const g = scene.add.graphics();
    g.setScrollFactor(f, 1);
    g.setDepth(depth);
    return g;
  }

  // Map a world x-range to layer x-range for parallax factor f.
  // An object drawn at layer x appears on screen at x - camX * f.
  // We want it visible while the camera is between x0 and x1.
  function span(x0, x1, f) { return [(x0 - AD.WIDTH) * f, x1 * f + AD.WIDTH]; }

  const themes = {
    nl: {
      name: 'nl', label: 'The Netherlands',
      sky: [0x7d8597, 0xc9d1d9],
      ground: 0x5a5a5a, groundTop: 0x5f7f3a, groundSpeck: 0x4a4a4a,
      platform: 0x9c4a2e, platformLine: 0x6e3420,
      weather: 'rain',
      draw(scene, x0, x1) {
        const far = layer(scene, 0.2, -9), near = layer(scene, 0.5, -8);
        let [a, b] = span(x0, x1, 0.2);
        for (let x = a; x < b; x += 420) { // windmills
          far.fillStyle(0x5c677d, 1);
          far.fillTriangle(x, 400, x + 40, 400, x + 20, 260);
          far.lineStyle(6, 0x5c677d, 1);
          far.lineBetween(x - 30, 240, x + 70, 300); far.lineBetween(x - 30, 300, x + 70, 240);
        }
        [a, b] = span(x0, x1, 0.5);
        const cols = [0x8d5a3b, 0x6d2e46, 0x3d5a80, 0x7f5539, 0x2f3e46];
        for (let x = a; x < b; x += 60) { // canal houses
          const h = 120 + rnd() * 80, top = 416 - h;
          near.fillStyle(pick(cols), 1); near.fillRect(x, top, 56, h);
          near.fillTriangle(x, top, x + 56, top, x + 28, top - 24);
          near.fillStyle(0xf8f3d4, 0.8);
          for (let y = top + 14; y < 390; y += 32) { near.fillRect(x + 10, y, 12, 18); near.fillRect(x + 34, y, 12, 18); }
        }
      }
    },

    vietnam: {
      name: 'vietnam', label: 'Vietnam',
      sky: [0xff9a76, 0xffe5b4],
      ground: 0x8d6e4a, groundTop: 0x6a994e, groundSpeck: 0x7a5c3a,
      platform: 0xb5835a, platformLine: 0x7f5539,
      draw(scene, x0, x1) {
        const far = layer(scene, 0.15, -9), near = layer(scene, 0.45, -8);
        far.fillStyle(0xfff1a8, 1); far.fillCircle(x0 * 0.15 + 600, 120, 50); // sun
        let [a, b] = span(x0, x1, 0.15);
        far.fillStyle(0x7fa36b, 1);
        for (let x = a; x < b; x += 160) far.fillTriangle(x - 60, 420, x + 80, 420, x + 10, 250 + rnd() * 60); // karst hills
        [a, b] = span(x0, x1, 0.45);
        for (let x = a; x < b; x += 140 + rnd() * 80) { // palm trees
          near.fillStyle(0x6b4f35, 1); near.fillRect(x, 300, 8, 120);
          near.fillStyle(0x3a7d44, 1);
          near.fillEllipse(x - 18, 300, 50, 14); near.fillEllipse(x + 26, 300, 50, 14);
          near.fillEllipse(x + 4, 290, 20, 40);
        }
        for (let x = a; x < b; x += 36) { // lantern string
          near.fillStyle(pick([0xe63946, 0xf4a261, 0xffd166]), 1);
          near.fillEllipse(x, 120 + Math.sin(x / 60) * 10, 14, 18);
        }
      }
    },

    bondi: {
      name: 'bondi', label: 'Bondi Beach, Sydney',
      sky: [0x00b4d8, 0xcaf0f8],
      ground: 0xe9c46a, groundTop: 0xf6e7b4, groundSpeck: 0xd4a84f,
      platform: 0xf1faee, platformLine: 0x457b9d,
      draw(scene, x0, x1) {
        const far = layer(scene, 0.1, -9), mid = layer(scene, 0.3, -8.5), near = layer(scene, 0.55, -8);
        far.fillStyle(0xfff3b0, 1); far.fillCircle(x0 * 0.1 + 650, 90, 40);
        let [a, b] = span(x0, x1, 0.1);
        far.fillStyle(0x0077b6, 1); far.fillRect(a, 330, b - a, 90); // ocean
        far.fillStyle(0xffffff, 0.7);
        for (let x = a; x < b; x += 70) far.fillRect(x, 340 + (x % 3) * 18, 30, 3);
        [a, b] = span(x0, x1, 0.3);
        for (let x = a; x < b; x += 90) { // apartments on the hill
          const h = 60 + rnd() * 70;
          mid.fillStyle(pick([0xf1faee, 0xe9d8a6, 0xa8dadc, 0xffd6a5]), 1); mid.fillRect(x, 330 - h, 80, h);
          mid.fillStyle(0x457b9d, 0.6); for (let y = 340 - h; y < 320; y += 16) mid.fillRect(x + 8, y, 64, 6);
        }
        [a, b] = span(x0, x1, 0.55);
        for (let x = a; x < b; x += 520) { // lifeguard tower
          near.fillStyle(0xd62828, 1); near.fillRect(x, 330, 50, 30);
          near.fillStyle(0xffd166, 1); near.fillRect(x, 330, 50, 6);
          near.fillStyle(0x6c584c, 1); near.fillRect(x + 6, 360, 6, 56); near.fillRect(x + 38, 360, 6, 56);
        }
      }
    },

    suburb: {
      name: 'suburb', label: 'Sydney suburbs',
      sky: [0x8ecae6, 0xe0fbfc],
      ground: 0x6b705c, groundTop: 0x80b918, groundSpeck: 0x5a5e4c,
      platform: 0xbc6c25, platformLine: 0x8a4f1c,
      draw(scene, x0, x1) {
        const far = layer(scene, 0.2, -9), near = layer(scene, 0.5, -8);
        let [a, b] = span(x0, x1, 0.2);
        for (let x = a; x < b; x += 110) { // jacaranda trees
          far.fillStyle(0x5a4632, 1); far.fillRect(x + 20, 330, 8, 90);
          far.fillStyle(0x9d7bd8, 1); far.fillCircle(x + 24, 320, 36); far.fillCircle(x, 335, 24); far.fillCircle(x + 50, 335, 24);
        }
        [a, b] = span(x0, x1, 0.5);
        for (let x = a; x < b; x += 170) { // tin roof houses + power poles
          near.fillStyle(pick([0xfefae0, 0xe9edc9, 0xddb892, 0xccd5ae]), 1); near.fillRect(x, 340, 110, 76);
          near.fillStyle(pick([0x8d99ae, 0xb23a48, 0x2b2d42]), 1); near.fillTriangle(x - 10, 340, x + 120, 340, x + 55, 300);
          near.fillStyle(0x6c757d, 1); near.fillRect(x + 140, 240, 5, 176);
          near.lineStyle(1, 0x333333, 0.6); near.lineBetween(x + 142, 250, x + 312, 250);
        }
      }
    },

    city: {
      name: 'city', label: 'Sydney CBD at night',
      sky: [0x0b132b, 0x3a3f7a],
      ground: 0x495057, groundTop: 0xadb5bd, groundSpeck: 0x343a40,
      platform: 0x6c757d, platformLine: 0x343a40,
      draw(scene, x0, x1) {
        const far = layer(scene, 0.15, -9), near = layer(scene, 0.45, -8);
        let [a, b] = span(x0, x1, 0.15);
        far.fillStyle(0xffffff, 0.8);
        for (let i = 0; i < 60; i++) far.fillRect(a + rnd() * (b - a), rnd() * 200, 2, 2); // stars
        // Harbour bridge arch + Opera House sails, our love letter to Sydney
        const bx = a + 300;
        far.lineStyle(8, 0x1c2541, 1);
        far.beginPath(); far.arc(bx + 160, 420, 160, Math.PI, 0); far.strokePath();
        far.fillStyle(0x1c2541, 1); far.fillRect(bx - 20, 330, 360, 10);
        far.fillStyle(0xe9ecef, 1);
        const ox = bx + 420;
        far.fillTriangle(ox, 400, ox + 50, 400, ox + 40, 330);
        far.fillTriangle(ox + 40, 400, ox + 100, 400, ox + 85, 315);
        far.fillTriangle(ox + 90, 400, ox + 140, 400, ox + 128, 345);
        [a, b] = span(x0, x1, 0.45);
        for (let x = a; x < b; x += 80 + rnd() * 30) { // towers with lit windows
          const h = 140 + rnd() * 180;
          near.fillStyle(pick([0x1c2541, 0x283655, 0x22223b]), 1); near.fillRect(x, 416 - h, 70, h);
          for (let y = 426 - h; y < 400; y += 14) for (let wx = x + 6; wx < x + 64; wx += 12) {
            if (rnd() > 0.45) { near.fillStyle(0xffd166, 0.85); near.fillRect(wx, y, 6, 8); }
          }
        }
      }
    }
  };

  return themes;
})();
