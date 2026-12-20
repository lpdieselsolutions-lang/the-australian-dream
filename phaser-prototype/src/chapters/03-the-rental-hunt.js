// Chapter 3: the Sydney rental hunt. Inspections, rejections, a scam,
// and finally a share house with 12 Brazilian guys.
AD.chapterFiles.push({
  id: 'the-rental-hunt',
  number: 3,
  title: 'The Rental Hunt',
  currency: 'AUD',
  startMoney: 900,
  coinValue: 10,
  hud: [],

  intro: [
    'Hostel life gets old fast. Time to find a real place.',
    'Sydney rentals: forty people at every inspection, a week\'s rent upfront, and "no Australian rental history? Next."',
    'And somewhere out there, a listing that looks too good to be true...'
  ],
  outro: [
    'Twelve Brazilian guys. Four bedrooms. One bathroom. Bunk beds and a fridge that was never, ever quiet.',
    'The conditions were rough. The vibe was not.\n\nSunday churrasco, football on a tiny TV, and a lot of "bora, bora!"',
    'Next problem: paying for it. I needed a job.'
  ],

  zones: [
    { from: 0, theme: 'suburb', name: 'Sydney suburbs: rental hunt',
      enterText: 'Find somewhere to live. Watch out for agents, rejection emails and anything that looks too good to be true.' }
  ],

  map: AD.map(
    [
      '..........',
      '..........',
      '.P........',
      '##########',
      '##########'
    ],
    [
      '...c.c.c.......',
      '...=====.......',
      '...............',
      '...............',
      '..........I....',
      '###############',
      '###############'
    ],
    [
      '.......e......',
      '..............',
      '..c.c.........',
      '..===.....M...',
      '.........===..',
      '..............',
      '.....a........',
      '######...#####',
      '######...#####'
    ],
    [
      '..............',
      '..c.c.c.c.....',
      '..=======.....',
      '..............',
      '..............',
      '.........I....',
      '##############',
      '##############'
    ],
    [
      '....c.c.c.c.......',
      '....=======.......',
      '..................',
      '..................',
      '..........S.......',
      '##################',
      '##################'
    ],
    [
      '..............',
      '..M...........',
      '.===..........',
      '......c.c.c...',
      '......=====...',
      '..............',
      '..a......a.K..',
      '##############',
      '##############'
    ],
    [
      '.....e........',
      '..............',
      '..c.c.c.......',
      '..=====.......',
      '..........I...',
      '###..#########',
      '###..#########'
    ],
    [
      '...........',
      '.c.c.c.c...',
      '.=======...',
      '...........',
      '...........',
      '..a.....M..',
      '###########',
      '###########'
    ],
    [
      '...................',
      '...................',
      '...........G.......',
      '###################',
      '###################'
    ]
  ),

  enemies: {
    a: { sprite: 'agent', speed: 70, cost: 0, hitText: '"Sorry mate, it\'s already gone." The agent didn\'t even look up.', stompText: 'Application withdrawn!' },
    e: { sprite: 'email', fly: true, speed: 70, range: 150, cost: 0, hitText: '"Unfortunately, your application has been unsuccessful at this time."', stompText: 'Archived.' }
  },

  objects: {
    I: {
      building: { w: 120, h: 110, wall: 0xfefae0, roof: 0x8d99ae, door: 0x6c757d, window: 0x90e0ef, accent: 0x8d99ae, style: 'pitched' },
      label: 'OPEN FOR\nINSPECTION',
      labelBg: '#e63946dd',
      action(api, obj) {
        const lines = [
          'Inspection: 47 people in the queue. You never hear back.',
          '1 bedroom, A$550 a week. "Cosy." It is a cupboard with a window.',
          '"No Australian rental history? Sorry, next."',
          'They want 6 weeks upfront, payslips and two local references. You have a backpack.'
        ];
        obj.visits = (obj.visits || 0);
        api.say(lines[(api.scene.objects.indexOf(obj) + obj.visits++) % lines.length], '#ffe8a3');
      }
    },
    S: {
      building: { w: 160, h: 140, wall: 0xffffff, roof: 0x00b4d8, door: 0xffd23f, window: 0x00b4d8, accent: 0xffd23f, style: 'pitched' },
      label: '★ 1BR, OCEAN VIEWS ★\nA$250/week!! Must go today!',
      labelBg: '#00b4d8ee',
      once: true,
      action(api) {
        const loss = Math.min(api.getMoney(), 800);
        api.money(-loss);
        api.flag('scammed');
        api.say('You sent an A$800 "holding deposit" to a landlord who is "overseas for work". The listing vanished. You got scammed.', '#ff6b6b', 6000);
      }
    }
  },

  postcards: [
    { tag: 'bad', text: 'Every inspection felt like an audition I hadn\'t rehearsed for.' },
    { tag: 'ugly', text: 'Too good to be true. It was. Lesson learnt the hard way: never pay before you see the keys.' },
    { tag: 'good', text: 'A stranger at an inspection gave me her number and said "if you get stuck, call me". Aussies are good people.' }
  ],

  goal: {
    building: { w: 200, h: 170, wall: 0xddb892, roof: 0x6b705c, door: 0x009c3b, window: 0xffdf00, accent: 0x009c3b, style: 'pitched' },
    label: 'Share house: 12 Brazilian guys\nBond A$200',
    labelBg: '#009c3bdd',
    labelColor: '#ffdf00',
    check(api) {
      if (api.getMoney() < 200) return `The bond is A$200. You have A$${api.getMoney()}. Grab some cash first.`;
      return null;
    },
    onReach(api) { api.money(-200); },
    successText: '"Tem vaga!" There\'s a spot. A bunk in a room with three guys. Home, sort of.'
  }
});
