// Chapter 1: saving up for the Working Holiday Visa (subclass 417), €500.
AD.chapterFiles.push({
  id: 'the-visa',
  number: 1,
  title: 'The Visa',
  currency: 'EUR',
  startMoney: 0,
  coinValue: 25,

  intro: [
    'Every big move starts with a small, slightly terrifying click.',
    'The Working Holiday Visa for Australia. One year. Work, travel, figure it out as you go.',
    'Price tag: €500.\n\nTime to save up.'
  ],
  outro: [
    'Visa granted.\n\nJust like that, a whole country said: alright mate, come on over.',
    'Next stop was not home though. First, a detour through Vietnam...'
  ],

  zones: [
    { from: 0, theme: 'nl', name: 'Back home: grey skies, big plans', enterText: 'Collect €500 for the Working Holiday Visa. Stomp the bills before they eat your savings.' }
  ],

  map: AD.map(
    [
      '..........',
      '..........',
      '..........',
      '.P........',
      '##########',
      '##########'
    ],
    [
      '...c.c.c....',
      '..======....',
      '............',
      '............',
      '.........b..',
      '############',
      '############'
    ],
    [
      '...........',
      '....M......',
      '...===.....',
      '...........',
      '...........',
      '..c.....c..',
      '..=..J..=..',
      '...........',
      '###########',
      '###########'
    ],
    [
      '.....f.......',
      '.............',
      '..c.c.c......',
      '.......c.c...',
      '.............',
      '.............',
      '....b....b...',
      '#####...#####',
      '#####...#####'
    ],
    [
      '..........',
      '.....c....',
      '....===...',
      '.c........',
      '.==.......',
      '..........',
      '.......K..',
      '##########',
      '##########'
    ],
    [
      '....c.c.c.c...',
      '....=======...',
      '..............',
      '..........M...',
      '.f.....=====..',
      '..............',
      '..b......b....',
      '##############',
      '##############'
    ],
    [
      '.c......c..',
      '.==....==..',
      '...........',
      '...........',
      '....J......',
      '###....####',
      '###....####'
    ],
    [
      '..............',
      '...c.c.c......',
      '...=====...f..',
      '..............',
      '..........c.c.',
      '.........====.',
      '..............',
      '.b...b........',
      '##############',
      '##############'
    ],
    [
      '..M.......',
      '.===......',
      '..........',
      '..........',
      '....c.c...',
      '..........',
      '........K.',
      '##########',
      '##########'
    ],
    [
      '...............',
      '..c.c..........',
      '..===..........',
      '..........G....',
      '...............',
      '###############',
      '###############'
    ]
  ),

  enemies: {
    b: { sprite: 'bill', speed: 55, cost: 25, hitText: 'An energy bill hit you. Saving money is hard.', stompText: 'Bill paid!' },
    f: { sprite: 'paper', fly: true, speed: 70, range: 140, cost: 0, hitText: 'Paperwork! Health declaration, bank statements, passport copies...', stompText: 'Filed.' }
  },

  objects: {
    J: {
      building: { w: 96, h: 100, wall: 0x8d5a3b, roof: 0x3d2c1e, door: 0x2f3e46, window: 0xffd166, accent: 0xe63946, style: 'shop' },
      label: 'Extra shift\n+€75',
      once: true,
      action(api) { api.money(75); api.say('Double shift done. Feet hurt, wallet happy.', '#9ef01a'); }
    }
  },

  postcards: [
    { tag: 'good', text: 'The first time I said it out loud: "I\'m going to Australia." It sounded made up. Then it didn\'t.' },
    { tag: 'bad', text: 'Saying no to nights out to save. Every euro had a job, and that job was a kangaroo-shaped dream.' },
    { tag: 'ugly', text: 'Filling in visa forms at 1am, googling every second question just to be sure.' }
  ],

  goal: {
    building: { w: 150, h: 150, wall: 0xe9ecef, roof: 0x1d3557, door: 0x1d3557, window: 0x90e0ef, accent: 0x1d3557, style: 'flat' },
    label: 'Working Holiday Visa\nApplication: €500',
    labelBg: '#1d3557dd',
    check(api) {
      if (api.getMoney() < 500) return `The visa costs €500. You have €${api.getMoney()}. Keep saving!`;
      return null;
    },
    onReach(api) { api.money(-500); },
    successText: 'VISA GRANTED! Subclass 417. Australia, here I come.'
  }
});
