class TitleScene extends Phaser.Scene {
  constructor() { super('Title'); }
  create() {
    this.starting = false;
    const W = AD.WIDTH, H = AD.HEIGHT;
    const g = this.add.graphics();
    g.fillGradientStyle(0xff9a3c, 0xff9a3c, 0x2a9d8f, 0x2a9d8f, 1); g.fillRect(0, 0, W, H);
    g.fillStyle(0xffe066, 1); g.fillCircle(W / 2, 300, 90);
    g.fillStyle(0xb5542d, 1); g.fillEllipse(W / 2 + 40, 380, 520, 120); // red centre
    g.fillStyle(0x1b4332, 1); g.fillRect(0, 400, W, 80);
    // a kangaroo silhouette, because of course
    g.fillStyle(0x1b1b1b, 1);
    g.fillEllipse(170, 368, 60, 34); g.fillEllipse(196, 344, 18, 26); g.fillTriangle(140, 372, 90, 392, 146, 380);
    g.fillTriangle(196, 330, 200, 316, 204, 332); g.fillRect(180, 380, 26, 8);

    this.add.text(W / 2, 90, 'THE AUSTRALIAN DREAM', {
      fontFamily: 'monospace', fontSize: '44px', color: '#fff8e7', stroke: '#3d2c1e', strokeThickness: 8
    }).setOrigin(0.5);
    this.add.text(W / 2, 140, 'a backpacker\'s true story, one hurdle at a time', {
      fontFamily: 'monospace', fontSize: '16px', color: '#3d2c1e'
    }).setOrigin(0.5);

    const unlocked = AD.progress.load().unlocked;
    const start = this.add.text(W / 2, 200, '[ PRESS SPACE OR TAP TO START ]', {
      fontFamily: 'monospace', fontSize: '20px', color: '#ffffff', stroke: '#000', strokeThickness: 4
    }).setOrigin(0.5).setInteractive({ useHandCursor: true });
    this.tweens.add({ targets: start, alpha: 0.4, duration: 700, yoyo: true, repeat: -1 });

    // chapter select
    AD.chapters.forEach((ch, i) => {
      const open = i < unlocked;
      const t = this.add.text(W / 2, 245 + i * 26, `${i + 1}. ${open ? ch.title : '???'}`, {
        fontFamily: 'monospace', fontSize: '16px', color: open ? '#fff8e7' : '#ffffff66', stroke: '#000', strokeThickness: 3
      }).setOrigin(0.5);
      if (open) {
        t.setInteractive({ useHandCursor: true });
        t.on('pointerdown', (p, x, y, ev) => { ev.stopPropagation(); this.startChapter(i); });
      }
    });
    this.add.text(W / 2, H - 20, 'Arrows / WASD to move, SPACE to jump, ESC for menu, number keys pick a chapter', {
      fontFamily: 'monospace', fontSize: '12px', color: '#fff8e7'
    }).setOrigin(0.5);

    this.input.keyboard.once('keydown-SPACE', () => this.startChapter(0));
    start.on('pointerdown', () => this.startChapter(0));
    this.input.keyboard.on('keydown', ev => {
      const n = parseInt(ev.key, 10);
      if (n >= 1 && n <= Math.min(unlocked, AD.chapters.length)) this.startChapter(n - 1);
    });
  }
  startChapter(i) {
    if (this.starting) return;
    this.starting = true;
    const ch = AD.chapters[i];
    this.scene.start('Story', {
      title: `Chapter ${ch.number}: ${ch.title}`,
      pages: ch.intro,
      next: { scene: 'Level', data: { index: i } }
    });
  }
}
