const game = new Phaser.Game({
  type: Phaser.AUTO,
  parent: 'game',
  width: AD.WIDTH,
  height: AD.HEIGHT,
  pixelArt: true,
  backgroundColor: '#000000',
  physics: { default: 'arcade', arcade: { gravity: { y: 1500 }, debug: false } },
  scale: { mode: Phaser.Scale.FIT, autoCenter: Phaser.Scale.CENTER_BOTH },
  scene: [BootScene, TitleScene, StoryScene, AD.LevelScene]
});
window.game = game;
