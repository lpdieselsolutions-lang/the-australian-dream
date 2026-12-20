// One scene runs every chapter. A chapter is pure data (see src/chapters/).
//
// Map legend (15 rows, each char = 32x32 px tile):
//   #  ground            =  floating platform     c  coin
//   M  memory postcard   P  player start          G  chapter goal
//   K  checkpoint flag   .  empty
//   other lowercase letters: enemies defined in chapter.enemies
//   other uppercase letters: objects defined in chapter.objects
class LevelScene extends Phaser.Scene {
  constructor() { super('Level'); }

  init(data) {
    this.chapterIndex = data.index || 0;
    this.ch = AD.chapters[this.chapterIndex];
    this.brokeLock = false;
    this.lastCheckpoint = null;
    this.drainIdx = 0;
    this.goal = null;
  }

  create() {
    const ch = this.ch, T = AD.TILE;
    this.rows = ch.map.map(r => r.replace(/\s+$/, ''));
    this.cols = Math.max(...this.rows.map(r => r.length));
    this.rows = this.rows.map(r => r.padEnd(this.cols, '.'));
    this.levelW = this.cols * T;
    this.levelH = this.rows.length * T;

    this.state = {
      money: ch.startMoney || 0,
      flags: {},
      counts: Object.assign({}, ch.startCounts || {}),
      postcards: 0,
      done: false,
      frozen: false
    };
    this.zones = (ch.zones || [{ from: 0, theme: 'nl' }]).map((z, i) => Object.assign({ index: i }, z));
    this.zoneIdx = -1;
    this.drainClock = 0;

    this.physics.world.setBounds(0, 0, this.levelW, this.levelH + 400);
    this.physics.world.setBoundsCollision(true, true, false, false);

    this.buildSky();
    // Each zone draws its own scenery; layers fade in and out with the zone.
    this.zones.forEach((z, i) => {
      const x0 = z.from * T, x1 = (this.zones[i + 1] ? this.zones[i + 1].from : this.cols) * T;
      const before = this.children.list.length;
      AD.Themes[z.theme].draw(this, x0, x1);
      z.layers = this.children.list.slice(before);
      z.layers.forEach(l => l.setAlpha(0));
    });
    this.rain = this.add.particles(0, 0, 'raindrop', {
      x: { min: 0, max: AD.WIDTH + 100 }, y: -10, speedY: { min: 450, max: 650 }, speedX: -80,
      lifespan: 1100, quantity: 3, frequency: 16, alpha: 0.35
    }).setScrollFactor(0).setDepth(5);
    this.rain.emitting = false;

    this.solid = this.physics.add.staticGroup();
    this.coins = this.physics.add.staticGroup();
    this.enemies = this.physics.add.group();
    this.objects = [];
    this.postcards = [];
    this.checkpoints = [];
    let postcardIdx = 0, spawn = { x: 64, y: 300 };

    for (let r = 0; r < this.rows.length; r++) {
      for (let c = 0; c < this.cols; c++) {
        const ch_ = this.rows[r][c];
        const x = c * T, y = r * T;
        const tiles = AD.Sprites.tiles(this, AD.Themes[this.zoneAtCol(c).theme]);
        if (ch_ === '#') {
          const above = r > 0 ? this.rows[r - 1][c] : '.';
          this.solid.create(x, y, above === '#' ? tiles.fill : tiles.top).setOrigin(0).refreshBody();
        } else if (ch_ === '=') {
          this.solid.create(x, y, tiles.plat).setOrigin(0).refreshBody();
        } else if (ch_ === 'c') {
          const coin = this.coins.create(x + T / 2, y + T / 2, 'coin_' + (ch.currency || 'AUD'));
          this.tweens.add({ targets: coin, scaleX: 0.2, duration: 500, yoyo: true, repeat: -1, delay: (c * 37) % 500 });
        } else if (ch_ === 'M') {
          const text = (ch.postcards || [])[postcardIdx++];
          if (!text) continue;
          const pc = this.add.image(x + T / 2, y + T / 2, 'postcard').setScale(1.3);
          pc.memory = text;
          this.tweens.add({ targets: pc, y: pc.y - 6, duration: 800, yoyo: true, repeat: -1, ease: 'Sine.inOut' });
          this.postcards.push(pc);
        } else if (ch_ === 'P') {
          if (!spawn.set) spawn = { x: x + T / 2, y: y + T, set: true };
        } else if (ch_ === 'K') {
          const flag = this.add.graphics({ x: x + 12, y: y });
          flag.fillStyle(0xdddddd, 1).fillRect(0, 0, 3, 32).fillStyle(0x2a9d8f, 1).fillTriangle(3, 0, 3, 14, 18, 7);
          flag.cp = { x: x + T / 2, y: y + T };
          this.checkpoints.push(flag);
        } else if (ch_ === 'G') {
          this.goal = this.makeObject(ch.goal, x, y, true);
        } else if (/[a-z]/.test(ch_) && ch.enemies && ch.enemies[ch_]) {
          this.makeEnemy(ch.enemies[ch_], x + T / 2, y + T);
        } else if (/[A-Z]/.test(ch_) && ch.objects && ch.objects[ch_]) {
          this.objects.push(this.makeObject(ch.objects[ch_], x, y, false));
        }
      }
    }
    this.totalPostcards = this.postcards.length;

    // Player
    this.spawnPoint = spawn;
    this.player = this.physics.add.sprite(spawn.x, spawn.y - 40, 'player_a');
    this.player.setOrigin(0.5, 1).setDepth(10);
    this.player.body.setSize(16, 30).setOffset(4, 2);
    this.player.setCollideWorldBounds(true);
    this.player.setMaxVelocity(400, 900);
    this.invuln = 0; this.coyote = 0; this.jumpBuffer = 0; this.walkClock = 0;

    this.physics.add.collider(this.player, this.solid);
    this.physics.add.collider(this.enemies, this.solid);
    this.physics.add.overlap(this.player, this.coins, (p, coin) => this.collectCoin(coin));
    this.physics.add.overlap(this.player, this.enemies, (p, e) => this.touchEnemy(e));

    this.setSegmentBounds(0);
    this.cameras.main.startFollow(this.player, true, 0.12, 0.12, 0, 40);
    this.cameras.main.fadeIn(500);

    this.setupInput();
    this.buildHud();
    this.api = this.makeApi();
    this.updateZone(true);
    if (ch.onStart) ch.onStart(this.api);
  }

  // ---------------- construction helpers ----------------
  zoneAtCol(c) {
    let z = this.zones[0];
    for (const zone of this.zones) if (c >= zone.from) z = zone;
    return z;
  }

  // A zone with `separate: true` starts a new area you can only reach by
  // travelling (e.g. a flight). Camera and world are limited to that area.
  setSegmentBounds(zoneIndex) {
    const T = AD.TILE;
    let start = 0, end = this.cols;
    this.zones.forEach(z => {
      if (!z.separate) return;
      if (z.index <= zoneIndex) start = Math.max(start, z.from);
      else end = Math.min(end, z.from);
    });
    this.cameras.main.setBounds(start * T, 0, (end - start) * T, this.levelH);
    this.physics.world.setBounds(start * T, 0, (end - start) * T, this.levelH + 400);
  }

  buildSky() {
    this.skies = {};
    this.zones.forEach(z => {
      if (this.skies[z.theme]) return;
      const [top, bottom] = AD.Themes[z.theme].sky;
      const g = this.add.graphics().setScrollFactor(0).setDepth(-10).setAlpha(0);
      g.fillGradientStyle(top, top, bottom, bottom, 1);
      g.fillRect(0, 0, AD.WIDTH, AD.HEIGHT);
      this.skies[z.theme] = g;
    });
  }

  makeObject(def, x, y, isGoal) {
    const T = AD.TILE;
    let key = def.sprite;
    if (def.building) {
      key = 'bld_' + this.ch.id + '_' + (def.label || 'goal').replace(/\W/g, '');
      AD.Sprites.building(this, key, def.building);
    }
    const img = this.add.image(x + T / 2, y + T, key).setOrigin(0.5, 1).setDepth(def.depth || 2);
    if (def.scale) img.setScale(def.scale);
    img.def = def; img.isGoal = isGoal; img.inside = false; img.used = false;
    if (def.label) {
      img.labelText = this.add.text(img.x, img.y - img.displayHeight - 6, def.label, {
        fontFamily: 'monospace', fontSize: '13px', color: def.labelColor || '#ffffff',
        backgroundColor: def.labelBg || '#00000099', padding: { x: 5, y: 3 }, align: 'center'
      }).setOrigin(0.5, 1).setDepth(3);
    }
    return img;
  }

  makeEnemy(def, x, y) {
    const e = this.enemies.create(x, y - 2, 'enemy_' + def.sprite);
    e.setOrigin(0.5, 1).setDepth(8);
    e.def = def;
    e.dir = -1;
    if (def.fly) {
      e.body.setAllowGravity(false);
      e.baseY = y - 2; e.t = Math.random() * 6;
      e.startX = x;
    }
    return e;
  }

  // ---------------- input ----------------
  setupInput() {
    this.keys = this.input.keyboard.addKeys('LEFT,RIGHT,UP,SPACE,A,D,W,ESC');
    this.touch = { left: false, right: false, jump: false };
    if (!this.sys.game.device.input.touch) return;
    this.input.addPointer(2);
    const mk = (x, label, prop) => {
      const b = this.add.circle(x, AD.HEIGHT - 50, 34, 0xffffff, 0.18).setScrollFactor(0).setDepth(50).setInteractive();
      this.add.text(x, AD.HEIGHT - 50, label, { fontSize: '26px', color: '#fff' }).setOrigin(0.5).setScrollFactor(0).setDepth(51);
      b.on('pointerdown', () => { this.touch[prop] = true; });
      b.on('pointerup', () => { this.touch[prop] = false; });
      b.on('pointerout', () => { this.touch[prop] = false; });
    };
    mk(60, '◀', 'left'); mk(150, '▶', 'right'); mk(AD.WIDTH - 70, '▲', 'jump');
  }

  // ---------------- HUD ----------------
  buildHud() {
    const style = { fontFamily: 'monospace', fontSize: '16px', color: '#ffffff', stroke: '#000000', strokeThickness: 4 };
    this.add.rectangle(0, 0, AD.WIDTH, 34, 0x000000, 0.45).setOrigin(0).setScrollFactor(0).setDepth(40);
    this.hudTitle = this.add.text(10, 8, `Ch.${this.ch.number} ${this.ch.title}`, style).setScrollFactor(0).setDepth(41);
    this.hudMoney = this.add.text(AD.WIDTH - 10, 8, '', style).setOrigin(1, 0).setScrollFactor(0).setDepth(41);
    this.hudExtra = this.add.text(AD.WIDTH / 2 + 40, 8, '', style).setOrigin(0.5, 0).setScrollFactor(0).setDepth(41);
    this.hudZone = this.add.text(10, 40, '', Object.assign({}, style, { fontSize: '13px', color: '#ffe8a3' })).setScrollFactor(0).setDepth(41);
    this.toastBox = this.add.text(AD.WIDTH / 2, 80, '', {
      fontFamily: 'monospace', fontSize: '16px', color: '#ffffff', backgroundColor: '#000000cc',
      padding: { x: 12, y: 8 }, align: 'center', wordWrap: { width: 560 }
    }).setOrigin(0.5, 0).setScrollFactor(0).setDepth(45).setVisible(false);
    this.refreshHud();
  }

  refreshHud() {
    const s = this.state;
    this.hudMoney.setText(AD.formatMoney(s.money, this.ch.currency));
    const extras = (this.ch.hud || []).map(h => `${h.label}: ${h.flag ? (s.flags[h.flag] ? 'yes' : 'no') : (s.counts[h.key] || 0)}`);
    if (this.totalPostcards) extras.push(`Memories ${s.postcards}/${this.totalPostcards}`);
    this.hudExtra.setText(extras.join('   '));
  }

  say(text, color, ms) {
    this.toastBox.setText(text).setColor(color || '#ffffff').setVisible(true).setAlpha(1);
    if (this.toastTimer) this.toastTimer.remove();
    this.toastTimer = this.time.delayedCall(ms || Math.max(2200, text.length * 55), () => {
      this.tweens.add({ targets: this.toastBox, alpha: 0, duration: 300, onComplete: () => this.toastBox.setVisible(false) });
    });
  }

  floatText(x, y, text, color) {
    const t = this.add.text(x, y, text, { fontFamily: 'monospace', fontSize: '15px', color: color || '#ffd23f', stroke: '#000', strokeThickness: 3 })
      .setOrigin(0.5).setDepth(30);
    this.tweens.add({ targets: t, y: y - 40, alpha: 0, duration: 900, onComplete: () => t.destroy() });
  }

  // ---------------- API for chapter scripts ----------------
  makeApi() {
    const scene = this, s = this.state;
    return {
      scene,
      get player() { return scene.player; },
      money(delta, showAt) {
        s.money = Math.max(0, s.money + delta);
        const p = showAt || scene.player;
        scene.floatText(p.x, p.y - 50, (delta >= 0 ? '+' : '-') + AD.formatMoney(Math.abs(delta), scene.ch.currency), delta >= 0 ? '#9ef01a' : '#ff6b6b');
        scene.refreshHud();
        if (s.money <= 0 && delta < 0 && scene.ch.brokeText) scene.goBroke();
      },
      getMoney: () => s.money,
      flag(name, val = true) { s.flags[name] = val; scene.refreshHud(); },
      hasFlag: name => !!s.flags[name],
      count(name, delta) { s.counts[name] = (s.counts[name] || 0) + delta; scene.refreshHud(); },
      getCount: name => s.counts[name] || 0,
      say: (t, c, ms) => scene.say(t, c, ms),
      flyTo: (zoneIndex, caption) => scene.flyTo(zoneIndex, caption),
      remove(obj) { obj.used = true; if (obj.labelText) obj.labelText.destroy(); scene.tweens.add({ targets: obj, alpha: 0, duration: 300 }); }
    };
  }

  // ---------------- gameplay events ----------------
  collectCoin(coin) {
    const v = this.ch.coinValue || 1;
    this.state.money += v;
    this.floatText(coin.x, coin.y - 10, '+' + AD.formatMoney(v, this.ch.currency));
    coin.destroy();
    this.refreshHud();
  }

  touchEnemy(e) {
    if (this.state.frozen || e.dead) return;
    const p = this.player;
    const stomp = p.body.velocity.y > 50 && p.body.bottom <= e.body.top + 12 && e.def.stompable !== false;
    if (stomp) {
      e.dead = true; e.body.enable = false;
      p.setVelocityY(-420);
      if (e.def.stompText) this.floatText(e.x, e.y - 40, e.def.stompText, '#ffffff');
      this.tweens.add({ targets: e, scaleY: 0.1, alpha: 0, duration: 250, onComplete: () => e.destroy() });
      return;
    }
    if (this.invuln > 0) return;
    if (e.def.harmlessIf && this.state.flags[e.def.harmlessIf]) {
      if (!e.waved) { e.waved = true; this.floatText(e.x, e.y - 40, e.def.friendlyText || 'Hey!', '#ffffff'); }
      return;
    }
    this.invuln = 1300;
    p.setVelocity(p.x < e.x ? -260 : 260, -300);
    if (e.def.hitText) this.say(e.def.hitText, '#ffb4a2');
    if (e.def.cost) this.api.money(-e.def.cost, p);
  }

  goBroke() {
    if (this.state.done || this.brokeLock) return;
    this.brokeLock = true;
    this.state.frozen = true;
    this.player.setVelocity(0);
    this.say(this.ch.brokeText + '\n\nRestarting chapter...', '#ff6b6b', 3200);
    this.time.delayedCall(3300, () => this.scene.restart({ index: this.chapterIndex }));
  }

  respawn() {
    const cp = this.lastCheckpoint || this.spawnPoint;
    this.player.setPosition(cp.x, cp.y - 10).setVelocity(0);
    this.invuln = 1000;
    this.say(this.ch.fallText || 'Oops. Watch your step, mate.', '#ffffff', 1800);
  }

  flyTo(zoneIndex, caption) {
    const z = this.zones[zoneIndex];
    this.state.frozen = true;
    this.player.setVelocity(0).body.setAllowGravity(false);
    const cam = this.cameras.main;
    // little plane takes off across the screen
    const pl = this.add.image(this.player.x - 120, this.player.y - 60, 'plane').setDepth(20);
    this.tweens.add({ targets: pl, x: pl.x + 700, y: pl.y - 220, duration: 1800, ease: 'Quad.in' });
    this.player.setVisible(false);
    this.time.delayedCall(1300, () => cam.fadeOut(700));
    this.time.delayedCall(2100, () => {
      const black = this.add.rectangle(0, 0, AD.WIDTH, AD.HEIGHT, 0x000000).setOrigin(0).setScrollFactor(0).setDepth(99);
      const cap = this.add.text(AD.WIDTH / 2, AD.HEIGHT / 2, caption || '', {
        fontFamily: 'monospace', fontSize: '22px', color: '#ffffff', align: 'center', wordWrap: { width: 600 }
      }).setOrigin(0.5).setScrollFactor(0).setDepth(100);
      const spawnX = (z.spawnCol != null ? z.spawnCol : z.from + 2) * AD.TILE + 16;
      pl.destroy();
      this.setSegmentBounds(zoneIndex);
      this.player.setPosition(spawnX, 200).setVisible(true).body.setAllowGravity(true);
      this.lastCheckpoint = { x: spawnX, y: 300 };
      cam.resetFX();
      cam.setAlpha(1);
      this.time.delayedCall(2600, () => {
        cap.destroy();
        this.tweens.add({ targets: black, alpha: 0, duration: 700, onComplete: () => black.destroy() });
        this.state.frozen = false;
        this.updateZone();
      });
    });
  }

  updateZone(first) {
    const z = this.zoneAtCol(Math.floor(this.player.x / AD.TILE));
    if (z.index === this.zoneIdx) return;
    const prev = this.zones[this.zoneIdx];
    this.zoneIdx = z.index;
    Object.entries(this.skies).forEach(([k, g]) => {
      this.tweens.add({ targets: g, alpha: k === z.theme ? 1 : 0, duration: first ? 0 : 900 });
    });
    this.zones.forEach(other => {
      this.tweens.add({ targets: other.layers, alpha: other === z ? 1 : 0, duration: first ? 0 : 900 });
    });
    this.rain.emitting = AD.Themes[z.theme].weather === 'rain';
    this.hudZone.setText((z.name || AD.Themes[z.theme].label));
    this.drainClock = 0;
    if (!first && z.enterText && (!prev || prev.index < z.index)) this.say(z.enterText, '#ffe8a3', 4500);
    if (first && z.enterText) this.time.delayedCall(700, () => this.say(z.enterText, '#ffe8a3', 4500));
  }

  showPostcard(pc) {
    this.toastBox.setVisible(false);
    this.state.postcards++;
    this.refreshHud();
    pc.destroy();
    this.state.frozen = true;
    this.physics.pause();
    const m = pc.memory;
    const tagColors = { good: '#2a9d8f', bad: '#e76f51', ugly: '#6c584c' };
    const box = this.add.container(AD.WIDTH / 2, AD.HEIGHT / 2).setScrollFactor(0).setDepth(90);
    const bg = this.add.rectangle(0, 0, 520, 230, 0xfff8e7).setStrokeStyle(6, 0x6c584c);
    const tag = this.add.text(-240, -95, ('A memory: the ' + (m.tag || 'good')).toUpperCase(), {
      fontFamily: 'monospace', fontSize: '14px', color: tagColors[m.tag || 'good']
    });
    const body = this.add.text(-240, -65, m.text, {
      fontFamily: 'Georgia, serif', fontSize: '18px', color: '#3d2c1e', wordWrap: { width: 480 }, lineSpacing: 4
    });
    const hint = this.add.text(240, 95, 'SPACE / tap', { fontFamily: 'monospace', fontSize: '12px', color: '#9c8a78' }).setOrigin(1, 1);
    box.add([bg, tag, body, hint]);
    box.setScale(0.6).setAlpha(0);
    this.tweens.add({ targets: box, scale: 1, alpha: 1, duration: 250, ease: 'Back.out' });
    const close = () => {
      this.input.keyboard.off('keydown-SPACE', close);
      this.input.off('pointerdown', close);
      box.destroy();
      this.physics.resume();
      this.state.frozen = false;
      this.jumpBuffer = 0;
    };
    this.time.delayedCall(400, () => {
      this.input.keyboard.once('keydown-SPACE', close);
      this.input.once('pointerdown', close);
    });
  }

  completeChapter() {
    const s = this.state;
    s.done = true; s.frozen = true;
    this.player.setVelocity(0, 0);
    const g = this.ch.goal;
    if (g.onReach) g.onReach(this.api);
    this.say(g.successText || 'Chapter complete!', '#9ef01a', 3800);
    const emitter = this.add.particles(this.goal.x, this.goal.y - 80, 'dot', {
      speed: { min: 120, max: 300 }, angle: { min: 200, max: 340 }, gravityY: 400, lifespan: 1400,
      tint: [0xffd23f, 0x2a9d8f, 0xe76f51, 0xffffff], quantity: 40, emitting: false
    }).setDepth(30);
    emitter.explode(60);
    AD.progress.unlock(this.chapterIndex + 2);
    this.time.delayedCall(3800, () => {
      this.cameras.main.fadeOut(600);
      this.time.delayedCall(650, () => {
        const next = this.chapterIndex + 1;
        const after = next < AD.chapters.length
          ? { scene: 'Story', data: { pages: AD.chapters[next].intro, title: `Chapter ${AD.chapters[next].number}: ${AD.chapters[next].title}`, next: { scene: 'Level', data: { index: next } } } }
          : { scene: 'Story', data: { pages: AD.endingPages, title: 'To be continued...', next: { scene: 'Title', data: {} } } };
        this.scene.start('Story', {
          title: `${this.ch.title}: complete`,
          pages: this.ch.outro,
          stats: `Memories found: ${s.postcards}/${this.totalPostcards}   Money left: ${AD.formatMoney(s.money, this.ch.currency)}`,
          next: after
        });
      });
    });
  }

  // ---------------- main loop ----------------
  update(time, delta) {
    const p = this.player, s = this.state, k = this.keys;
    if (Phaser.Input.Keyboard.JustDown(k.ESC)) { this.scene.start('Title'); return; }

    // enemies
    this.enemies.children.iterate(e => {
      if (!e || e.dead || !e.body) return;
      const d = e.def;
      if (d.fly) {
        e.t += delta / 1000;
        e.setVelocityY(Math.cos(e.t * 2) * 60);
        if (Math.abs(e.x - e.startX) > (d.range || 120)) e.dir = e.x > e.startX ? -1 : 1;
        e.setVelocityX(e.dir * (d.speed || 60));
      } else {
        if (e.body.blocked.left) e.dir = 1;
        if (e.body.blocked.right) e.dir = -1;
        if (e.body.blocked.down) {
          const aheadCol = Math.floor((e.x + e.dir * 14) / AD.TILE);
          const belowRow = Math.floor((e.body.bottom + 4) / AD.TILE);
          if (!this.isSolid(aheadCol, belowRow)) e.dir *= -1;
        }
        e.setVelocityX(e.dir * (d.speed || 60));
      }
      e.setFlipX(e.dir > 0);
    });

    if (s.frozen) { if (!s.done) p.setVelocityX(0); return; }

    // movement
    const left = k.LEFT.isDown || k.A.isDown || this.touch.left;
    const right = k.RIGHT.isDown || k.D.isDown || this.touch.right;
    const jumpPressed = Phaser.Input.Keyboard.JustDown(k.SPACE) || Phaser.Input.Keyboard.JustDown(k.UP) || Phaser.Input.Keyboard.JustDown(k.W) || (this.touch.jump && !this.touchJumpHeld);
    this.touchJumpHeld = this.touch.jump;
    const jumpHeld = k.SPACE.isDown || k.UP.isDown || k.W.isDown || this.touch.jump;
    const speed = (this.zones[this.zoneIdx] && this.zones[this.zoneIdx].speed) || 210;
    const onGround = p.body.blocked.down;

    if (this.invuln > 900) { /* knockback: no control */ }
    else if (left) { p.setVelocityX(-speed); p.setFlipX(true); }
    else if (right) { p.setVelocityX(speed); p.setFlipX(false); }
    else p.setVelocityX(p.body.velocity.x * 0.7);

    this.coyote = onGround ? 100 : this.coyote - delta;
    this.jumpBuffer = jumpPressed ? 120 : this.jumpBuffer - delta;
    if (this.jumpBuffer > 0 && this.coyote > 0) {
      p.setVelocityY(-680); this.coyote = 0; this.jumpBuffer = 0;
    }
    if (!jumpHeld && p.body.velocity.y < -250) p.setVelocityY(-250); // short hop

    // walk animation
    if (onGround && Math.abs(p.body.velocity.x) > 20) {
      this.walkClock += delta;
      p.setTexture(Math.floor(this.walkClock / 130) % 2 ? 'player_b' : 'player_a');
    } else p.setTexture(onGround ? 'player_a' : 'player_b');

    if (this.invuln > 0) { this.invuln -= delta; p.setAlpha(Math.floor(this.invuln / 80) % 2 ? 0.4 : 1); }
    else p.setAlpha(1);

    if (p.y > this.levelH + 60) this.respawn();

    this.updateZone();

    // drain (e.g. hostel nights)
    const zone = this.zones[this.zoneIdx];
    if (zone && zone.drain) {
      this.drainClock += delta;
      if (this.drainClock >= zone.drain.every) {
        this.drainClock = 0;
        const items = zone.drain.items || [zone.drain];
        const item = items[(this.drainIdx = ((this.drainIdx || 0) + 1)) % items.length];
        this.say(item.text, '#ffb4a2', 2200);
        this.api.money(-item.amount);
      }
    }

    const pb = p.getBounds();
    // checkpoints
    this.checkpoints.forEach(cp => {
      if (!cp.hit && Math.abs(cp.x - p.x) < 24) {
        cp.hit = true; this.lastCheckpoint = cp.cp;
        this.floatText(cp.x, cp.y - 10, 'Checkpoint', '#ffffff');
      }
    });
    // postcards
    for (const pc of this.postcards) {
      if (pc.active && Phaser.Geom.Intersects.RectangleToRectangle(pb, pc.getBounds())) { this.showPostcard(pc); break; }
    }
    // objects and goal
    const all = this.goal ? this.objects.concat([this.goal]) : this.objects;
    all.forEach(o => {
      if (o.used) return;
      const ob = o.getBounds();
      // shrink trigger to the lower middle part (the "door")
      const trig = new Phaser.Geom.Rectangle(ob.centerX - Math.min(40, ob.width / 2), ob.bottom - Math.min(60, ob.height), Math.min(80, ob.width), Math.min(60, ob.height));
      const inside = Phaser.Geom.Intersects.RectangleToRectangle(pb, trig);
      if (inside && !o.inside) {
        o.inside = true;
        if (o.isGoal) {
          const reason = o.def.check ? o.def.check(this.api) : null;
          if (reason) this.say(reason, '#ffe8a3');
          else this.completeChapter();
        } else if (o.def.action) {
          o.def.action(this.api, o);
          if (o.def.once) this.api.remove(o);
        } else if (o.def.text) {
          this.say(o.def.text);
        }
      } else if (!inside) o.inside = false;
    });
  }

  isSolid(c, r) {
    if (r < 0 || r >= this.rows.length || c < 0 || c >= this.cols) return false;
    const t = this.rows[r][c];
    return t === '#' || t === '=';
  }
}
AD.LevelScene = LevelScene;
