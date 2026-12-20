// Chapter 4: the job hunt. Print your CV, drop it at bars, get an RSA,
// and find the one place that says yes.
AD.chapterFiles.push({
  id: 'the-job-hunt',
  number: 4,
  title: 'The Job Hunt',
  currency: 'AUD',
  startMoney: 200,
  coinValue: 10,
  brokeText: 'Rent day beat you. Back to the start of the hunt.',
  hud: [
    { key: 'cv', label: 'CVs' },
    { key: 'dropped', label: 'Dropped' },
    { flag: 'rsa', label: 'RSA' }
  ],

  intro: [
    'Apparently, in Australia, you get a job by printing your CV on paper.',
    'Then you walk into bars. One by one. And hand it to whoever is behind the counter.',
    'No online form. No LinkedIn. Just you, a stack of paper and a lot of awkward smiles.\n\nAbsolute circus. Let\'s go.'
  ],
  outro: [
    '"Can you start Friday? Trial shift."\n\nFive words that changed everything.',
    'I had a bed, a job and a city that was slowly starting to feel like mine.',
    'The Australian Dream was not a straight line. But it was starting to look like a dream after all.'
  ],

  zones: [
    { from: 0, theme: 'city', name: 'Sydney CBD: CV drop-off night',
      enterText: 'Print CVs at the print shop, get your RSA, and drop a CV at 5 bars. Rent is due every week!',
      drain: { every: 30000, items: [{ amount: 60, text: 'Rent day! A$60 to the share house kitty.' }] } }
  ],

  map: AD.map(
    [
      '..............',
      '..............',
      '.P.....R......',
      '##############',
      '##############'
    ],
    [
      '...c.c.c......',
      '...=====......',
      '..............',
      '..............',
      '.........B....',
      '##############',
      '##############'
    ],
    [
      '.......e.......',
      '...............',
      '..c.c..........',
      '..===.....M....',
      '.........===...',
      '...............',
      '....i.....B....',
      '#####...#######',
      '#####...#######'
    ],
    [
      '...............',
      '..c.c.c.c......',
      '..=======......',
      '...............',
      '...............',
      '..........T....',
      '###############',
      '###############'
    ],
    [
      '....c.c.c.......',
      '....=====.......',
      '................',
      '................',
      '..i.......B..K..',
      '################',
      '################'
    ],
    [
      '..............',
      '..M...........',
      '.===..........',
      '......c.c.c...',
      '......=====...',
      '..............',
      '...i.....B....',
      '##############',
      '##############'
    ],
    [
      '.....e..........',
      '................',
      '..c.c.c.........',
      '..=====.........',
      '..R........B....',
      '####..##########',
      '####..##########'
    ],
    [
      '...........',
      '.c.c.c.c...',
      '.=======...',
      '...........',
      '...........',
      '..i.....M..',
      '###########',
      '###########'
    ],
    [
      '..................',
      '..................',
      '..........G.......',
      '##################',
      '##################'
    ]
  ),

  enemies: {
    i: { sprite: 'ibis', speed: 60, cost: 5, hitText: 'A bin chicken stole your sausage roll. -A$5', stompText: 'Bin chicken down!' },
    e: { sprite: 'email', fly: true, speed: 70, range: 160, cost: 0, hitText: '"We\'ve decided to move forward with other candidates."', stompText: 'Deleted.' }
  },

  objects: {
    R: {
      building: { w: 110, h: 100, wall: 0xe9ecef, roof: 0xd62828, door: 0x343a40, window: 0xadb5bd, accent: 0xd62828, style: 'shop' },
      label: 'Print shop\n10 CVs: A$5',
      action(api) {
        if (api.getMoney() < 5) { api.say('Not even A$5 for printing. Grab some coins.'); return; }
        api.money(-5); api.count('cv', 10);
        api.say('10 fresh CVs. Still warm. Smells like ambition.', '#9ef01a');
      }
    },
    T: {
      building: { w: 120, h: 110, wall: 0xf1faee, roof: 0x1d3557, door: 0x1d3557, window: 0xa8dadc, accent: 0x1d3557, style: 'flat' },
      label: 'RSA course\nA$60',
      labelBg: '#1d3557dd',
      action(api) {
        if (api.hasFlag('rsa')) { api.say('You already have your RSA. Responsible Service of Alcohol: certified.'); return; }
        if (api.getMoney() < 60) { api.say('The RSA course costs A$60. Collect some cash first.'); return; }
        api.money(-60); api.flag('rsa');
        api.say('RSA certificate unlocked. You now legally know when someone has had enough.', '#9ef01a');
      }
    },
    B: {
      building: { w: 120, h: 120, wall: 0x3c1642, roof: 0x086375, door: 0x1dd3b0, window: 0xff5fa2, accent: 0x1dd3b0, style: 'flat' },
      label: 'Bar\n(drop a CV)',
      labelColor: '#1dd3b0',
      action(api, obj) {
        if (obj.gotCv) { api.say('You already left a CV here. They remember you. Sort of.'); return; }
        if (api.getCount('cv') <= 0) { api.say('No CVs left! Find a print shop.', '#ffb4a2'); return; }
        api.count('cv', -1); api.count('dropped', 1); obj.gotCv = true;
        const replies = [
          '"Just leave it there, mate." (There is a bin right there.)',
          '"Have you got your RSA?"',
          '"We\'ll give you a call." They will not.',
          '"Manager\'s not in. Come back Thursday."',
          '"Any Australian experience?" How would I have that?!'
        ];
        api.say(replies[(api.getCount('dropped') - 1) % replies.length], '#ffe8a3');
      }
    }
  },

  postcards: [
    { tag: 'ugly', text: 'Walking into bar number nine with a sweaty stack of paper. The bartender was 19 and very confused.' },
    { tag: 'good', text: 'A bartender I\'d never met said "keep going mate, someone will say yes". He was right.' },
    { tag: 'good', text: 'Walking home past the Opera House at midnight. No job yet, but what a city to be broke in.' }
  ],

  goal: {
    building: { w: 170, h: 160, wall: 0x6a040f, roof: 0xffba08, door: 0xffba08, window: 0xffd166, accent: 0xffba08, style: 'shop' },
    label: 'The bar that said yes',
    labelBg: '#ffba08ee',
    labelColor: '#3d2c1e',
    check(api) {
      if (api.getCount('dropped') < 5) return `"Mate, how many places have you tried?" Drop your CV at 5 bars first (${api.getCount('dropped')}/5).`;
      if (!api.hasFlag('rsa')) return '"Love the energy. Got your RSA?" You need the RSA certificate first.';
      return null;
    },
    successText: '"Can you start Friday?" You\'ve got a trial shift!'
  }
});
