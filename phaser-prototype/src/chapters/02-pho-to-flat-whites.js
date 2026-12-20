// Chapter 2: from easy, cheap Vietnam to expensive, image-conscious Bondi.
AD.chapterFiles.push({
  id: 'pho-to-flat-whites',
  number: 2,
  title: 'From Pho to Flat Whites',
  currency: 'AUD',
  startMoney: 650,
  coinValue: 5,
  brokeText: 'Bondi ate your savings. Classic.',

  intro: [
    'Vietnam. Life was easy.\n\nA bowl of pho for two bucks, a scooter ride for one, and nobody in a hurry.',
    'But the visa was burning a hole in my passport. Sydney was waiting.',
    'Enjoy the slow life while it lasts. Then catch that flight.'
  ],
  outro: [
    'Bondi Beach. Postcard blue water, golden sand, and everyone in matching activewear.',
    'A$70 a night for a bunk bed. A$7 for a coffee. Nobody walks, everybody "trains".',
    'It was a shock. But standing on that sand on day one, I knew I was exactly where I wanted to be.',
    'Now I just needed somewhere to actually live...'
  ],

  zones: [
    { from: 0, theme: 'vietnam', name: 'Vietnam: cheap, slow, relaxed', speed: 170, spawnCol: 1,
      enterText: 'No rush here. Grab a banh mi, dodge the scooters, and head for the airport.' },
    { from: 74, theme: 'bondi', name: 'Bondi Beach, Sydney: A$70 a night', spawnCol: 77, separate: true,
      enterText: 'Welcome to Bondi! Everything costs money now. Get to the hostel before your savings melt.',
      drain: { every: 5000, items: [
        { amount: 7, text: 'Flat white: A$7' },
        { amount: 16, text: 'Acai bowl (for the photo): A$16' },
        { amount: 12, text: 'One schooner at the pub: A$12' },
        { amount: 9, text: 'Sunscreen, SPF 50+: A$9' },
        { amount: 5, text: 'Bus fare: A$5' }
      ] } }
  ],

  map: AD.map(
    // ---------- Vietnam (cols 0-73) ----------
    [
      '..........',
      '..........',
      '.P....B...',
      '##########',
      '##########'
    ],
    [
      '..c.c.c.....',
      '..=====.....',
      '............',
      '............',
      '.......v....',
      '############',
      '############'
    ],
    [
      '..............',
      '..M...........',
      '.===....c.c...',
      '.......====...',
      '..............',
      '...H.......v..',
      '##############',
      '##############'
    ],
    [
      '...c.c.......',
      '...===.......',
      '.............',
      '..........B..',
      '####..#######',
      '####..#######'
    ],
    [
      '...........',
      '..c.c.c....',
      '..=====....',
      '...........',
      '...........',
      '..v.....M..',
      '###########',
      '###########'
    ],
    [
      '.............#',
      '.............#',
      '.............#',
      '.............#',
      '.............#',
      '.......A.....#',
      '##############',
      '##############'
    ],
    // ---------- Bondi (cols 74+) ----------
    [
      '..........',
      '..........',
      '..........',
      '##########',
      '##########'
    ],
    [
      '.......s......',
      '..............',
      '..c.c.c.......',
      '..=====.......',
      '..............',
      '.........W....',
      '##############',
      '##############'
    ],
    [
      '..............',
      '..c.c.........',
      '.====.........',
      '..............',
      '.......j...K..',
      '###...########',
      '###...########'
    ],
    [
      '...M.........',
      '..===........',
      '.............',
      '.......c.c...',
      '......====...',
      '.............',
      '..L......j...',
      '#############',
      '#############'
    ],
    [
      '.....s........',
      '..............',
      '..c.c.c.......',
      '..=====.......',
      '..............',
      '...j.....W....',
      '##############',
      '##############'
    ],
    [
      '.............',
      '.c.c.........',
      '.===.....M...',
      '........===..',
      '.............',
      '....j........',
      '#####..######',
      '#####..######'
    ],
    [
      '...............',
      '...............',
      '..........G....',
      '###############',
      '###############'
    ]
  ),

  enemies: {
    v: { sprite: 'scooter', speed: 90, cost: 0, hitText: 'Beep beep! A scooter with a family of four on it. Nobody is upset.', stompText: 'Xin loi!' },
    j: { sprite: 'jogger', speed: 120, cost: 10, harmlessIf: 'fitIn', friendlyText: 'Love the leggings!',
         hitText: '"Sorry babe, 5k PB attempt!" A jogger in matching activewear knocks you flying. -A$10 in dropped change.', stompText: 'Rest day!' },
    s: { sprite: 'seagull', fly: true, speed: 80, range: 160, cost: 8, hitText: 'A seagull stole your chips. -A$8', stompText: 'Squawk!' }
  },

  objects: {
    B: {
      building: { w: 80, h: 80, wall: 0xf4a261, roof: 0xe63946, door: 0x6c584c, window: 0xffe8a3, accent: 0xe63946, style: 'shop' },
      label: 'Banh mi\nA$2',
      action(api) { api.money(-2); api.say('Best A$2 you will ever spend. Crunchy, spicy, perfect.', '#9ef01a'); }
    },
    H: {
      building: { w: 70, h: 60, wall: 0x9c6644, roof: 0x7f5539, door: 0x9c6644, window: 0x9c6644, accent: 0x7f5539, style: 'flat' },
      label: 'Hammock',
      action(api) { api.say('You lie down for a bit. Iced coffee, warm breeze. Nothing hurts here.', '#ffe8a3'); }
    },
    A: {
      sprite: 'plane',
      label: 'Flight to Sydney\nA$300',
      labelBg: '#1d3557dd',
      once: true,
      action(api) {
        api.money(-300);
        api.flyTo(1, 'Ho Chi Minh City to Sydney\n\n8 hours, one bad movie, zero sleep later...');
      }
    },
    W: {
      building: { w: 80, h: 80, wall: 0xffafcc, roof: 0x8338ec, door: 0x3a0ca3, window: 0xcdb4db, accent: 0x8338ec, style: 'shop' },
      label: 'Smoothie bowl\nA$19',
      action(api) { api.money(-19); api.say('It was mostly ice. You still posted it.', '#ffb4a2'); }
    },
    L: {
      building: { w: 110, h: 110, wall: 0x111111, roof: 0xff5fa2, door: 0xff5fa2, window: 0x333333, accent: 0xff5fa2, style: 'shop' },
      label: 'Designer activewear\nA$120',
      labelBg: '#ff5fa2dd',
      once: true,
      action(api) {
        if (api.getMoney() < 120) { api.say('Can\'t afford the leggings. The joggers can smell it.'); return; }
        api.money(-120);
        api.flag('fitIn');
        api.say('A$120 for leggings. But now the joggers treat you like one of their own.', '#ff9ecf');
      }
    }
  },

  postcards: [
    { tag: 'good', text: 'Vietnam taught me how little you actually need. A plastic stool, a bowl of noodles, good company.' },
    { tag: 'good', text: 'Last sunset in Vietnam. Sad to leave, buzzing to go.' },
    { tag: 'ugly', text: 'Checking my bank app after day three in Bondi. I closed it and pretended I hadn\'t.' },
    { tag: 'good', text: 'First swim at Bondi. Cold, salty, loud, beautiful. I laughed out loud in the water like an idiot.' }
  ],

  goal: {
    building: { w: 170, h: 170, wall: 0xffd6a5, roof: 0x2a9d8f, door: 0x264653, window: 0x48cae4, accent: 0x2a9d8f, style: 'flat' },
    label: 'Backpackers hostel\nA$70 x 3 nights',
    labelBg: '#2a9d8fdd',
    check(api) {
      if (api.getMoney() < 210) return `Three nights is A$210. You have A$${api.getMoney()}. Bondi is not cheap!`;
      return null;
    },
    onReach(api) { api.money(-210); },
    successText: 'Checked in! 12-bed dorm, one working shower, ocean view if you lean. Welcome to Sydney.'
  }
});
