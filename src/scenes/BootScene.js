class BootScene extends Phaser.Scene {
  constructor() { super('Boot'); }
  create() {
    AD.Sprites.bootAll(this);
    this.scene.start('Title');
  }
}
