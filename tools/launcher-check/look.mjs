// The question on the launcher's look: Classic until it is answered, tried on the whole launcher as it is pointed at, closed without an answer, answered with the keyboard, then changed in the settings.
export default async ({ ev, key, mouse, at, click, shot, wait, say }) => {
  const html = () => ev('document.documentElement.className'), on = () => ev(`[...document.querySelectorAll('.lookc')].findIndex(c => c === document.activeElement)`);
  for (let i = 0; i < 20 && !await ev(`!!document.querySelector('.lookc')`); i++) await wait(150);
  say('the question is asked at the first start', await ev(`document.querySelectorAll('.lookc').length`) === 5);
  await shot('1_question');
  for (const [i, look] of [[1, 'dark'], [2, 'forest'], [4, 'light'], [3, 'classic'], [0, 'night']]) {
    const b = await at(`(document.querySelectorAll('.lookc')[${i}])`);
    await mouse('mouseMoved', b.x - 9, b.y); await mouse('mouseMoved', b.x, b.y); await wait(250);
    const c = await html();
    say(`${look} pointed at: the launcher wears it`, look === 'classic' ? !/\bnew\b/.test(c) : look === 'light' ? c.split(' ').includes('light') && !/\bnew\b/.test(c) : c.includes('new') && c.split(' ').includes(look), c);
    await shot(`2_${look}`);
  }
  await key('Escape'); await wait(500);
  say('closed without an answer: asked again next time', await ev(`!document.querySelector('.lookc') && S.data.launcher.asksLook`) === true);
  await ev(`void askLook()`); await wait(400);
  say('the look in use, Classic at first, is in focus as it opens', await on() === 3 && await ev('S.data.launcher.style') === 'classic', String(await on()));
  await key('ArrowLeft'); await key('ArrowLeft'); await wait(150);
  say('the keyboard goes to the others', await on() === 1, String(await on()));
  await key('ArrowDown'); await wait(150);
  say('and down to the switch', await ev(`!!document.activeElement.dataset.mv`) === true);
  await key('ArrowUp'); await wait(150); for (let i = 0; i < 3; i++) await key('ArrowRight'); await wait(150);
  say('Classic in focus', await on() === 3, String(await on()));
  await key('Enter'); await wait(900);
  say('answered with Enter: Classic, not asked any more in this version', await ev(`!document.querySelector('.lookc') && S.data.launcher.style + ' ' + S.data.launcher.asksLook`) === 'classic false', await html());
  await ev(`void go('home')`); await wait(600); await shot('3_classic_home');
  await ev(`void go('settings')`); await wait(600); await shot('4_classic_settings');
  await ev(`run('launcher.set', { key: 'style', value: 'night' }).then(d => { setState(d); })`); await wait(700);
  say('changed in the settings', /\bnew\b.*\bnight\b/.test(await html()), await html());
  await shot('5_night_settings');
  for (const page of ['home', 'profiles', 'mods', 'browse', 'tools', 'data']) {
    await ev(`void go('${page}')`); await wait(900); await shot('6_night_' + page);
    say(`${page}: nothing wider than the window`, await ev(`document.documentElement.scrollWidth <= innerWidth && [...document.querySelectorAll('.screen, .screen > *')].every(e => e.getBoundingClientRect().right <= innerWidth + 1)`) === true);
  }
};
