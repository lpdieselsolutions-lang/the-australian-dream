// Story cards between levels. Pages are plain strings; text types out,
// SPACE / tap skips the typing, then moves to the next page.
class StoryScene extends Phaser.Scene {
  constructor() { super('Story'); }
  init(data) {
    this.title = data.title || '';
    this.pages = (data.pages && data.pages.length) ? data.pages : [''];
    this.stats = data.stats || '';
    this.next = data.next;
    this.page = 0;
    this.leaving = false;
    this.typing = false;
  }
  create() {
    const W = AD.WIDTH, H = AD.HEIGHT;
    this.cameras.main.setBackgroundColor('#1d1a16');
    this.add.text(W / 2, 50, this.title, { fontFamily: 'monospace', fontSize: '24px', color: '#ffd23f' }).setOrigin(0.5);
    if (this.stats) this.add.text(W / 2, 84, this.stats, { fontFamily: 'monospace', fontSize: '13px', color: '#9ef01a' }).setOrigin(0.5);
    this.body = this.add.text(W / 2, H / 2 + 10, '', {
      fontFamily: 'Georgia, serif', fontSize: '21px', color: '#fff8e7', align: 'center', wordWrap: { width: 640 }, lineSpacing: 8
    }).setOrigin(0.5);
    this.hint = this.add.text(W / 2, H - 30, '', { fontFamily: 'monospace', fontSize: '13px', color: '#9c8a78' }).setOrigin(0.5);
    this.cameras.main.fadeIn(400);
    this.showPage();
    this.input.keyboard.on('keydown-SPACE', () => this.advance());
    this.input.keyboard.on('keydown-ENTER', () => this.advance());
    this.input.on('pointerdown', () => this.advance());
  }
  showPage() {
    const full = this.pages[this.page];
    this.typing = true; this.body.setText('');
    let i = 0;
    if (this.typer) this.typer.remove();
    this.typer = this.time.addEvent({
      delay: 22, repeat: full.length - 1, callback: () => {
        this.body.setText(full.slice(0, ++i));
        if (i >= full.length) this.doneTyping();
      }
    });
    if (!full.length) this.doneTyping();
    this.hint.setText('');
  }
  doneTyping() {
    this.typing = false;
    this.hint.setText(this.page < this.pages.length - 1 ? 'SPACE / tap to continue' : 'SPACE / tap to play on');
  }
  advance() {
    if (this.leaving) return;
    if (this.typing) { this.typer.remove(); this.body.setText(this.pages[this.page]); this.doneTyping(); return; }
    if (this.page < this.pages.length - 1) { this.page++; this.showPage(); return; }
    this.leaving = true;
    this.cameras.main.fadeOut(400);
    this.time.delayedCall(420, () => this.scene.start(this.next.scene, this.next.data));
  }
}
