// Global namespace for the game. Everything hangs off window.AD.
window.AD = {
  TILE: 32,
  WIDTH: 800,
  HEIGHT: 480,
  chapterFiles: [],   // each chapter file pushes its config here
  chapters: [],       // ordered list, built in src/chapters/index.js

  progress: {
    load() {
      try { return JSON.parse(localStorage.getItem('ad_progress')) || { unlocked: 1 }; }
      catch (e) { return { unlocked: 1 }; }
    },
    unlock(n) {
      const p = this.load();
      if (n > p.unlocked) { p.unlocked = n; localStorage.setItem('ad_progress', JSON.stringify(p)); }
    }
  },

  formatMoney(amount, currency) {
    const sym = currency === 'EUR' ? '€' : 'A$';
    return sym + Math.max(0, Math.round(amount)).toLocaleString('en-AU');
  }
};

// Build a level map from blocks laid side by side. Each block is an array of
// strings; short blocks sit on the bottom (so a 5-row block fills rows 10-14).
// This keeps level files readable: one small block per idea.
AD.map = function (...blocks) {
  const H = 15;
  const out = Array.from({ length: H }, () => '');
  blocks.forEach(b => {
    const w = Math.max(...b.map(r => r.length));
    const padded = Array.from({ length: H - b.length }, () => '').concat(b);
    padded.forEach((r, i) => { out[i] += r.padEnd(w, '.'); });
  });
  return out;
};
