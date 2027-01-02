// The phone's and the tablet's pages (Android). The program, its state and what the buttons do are app.js's; only the
// pages differ: each is one column and does one thing, its title at the top with the way back, its lines open the next
// page, and a choice comes up from the bottom of the screen, where the thumb is. Nothing scrolls sideways.
'use strict';

const PI = {
  back: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M20 12H5m6-6.5L4.5 12l6.5 6.5"/></svg>',
  next: '<svg class="nx" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m9 5 7 7-7 7"/></svg>',
  more: '<svg viewBox="0 0 24 24" fill="currentColor"><circle cx="12" cy="5" r="2"/><circle cx="12" cy="12" r="2"/><circle cx="12" cy="19" r="2"/></svg>',
  plus: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"><path d="M12 5v14M5 12h14"/></svg>',
  check: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"><path d="m5 12.5 4.5 4.5L19 7.5"/></svg>',
  touch: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" stroke-linecap="round"><path d="M9 13V5.5a1.75 1.75 0 0 1 3.5 0V11l5 1.2a2 2 0 0 1 1.5 2.2L18.200 21H10l-4.500-5.500a1.700 1.700 0 0 1 2.500-2.200L9 14.500"/></svg>',
  video: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M3 5h18v12H3zM8 21h8M12 17v4"/></svg>',
  hd: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M12 3l2 6 6 2-6 2-2 6-2-6-6-2 6-2 2-6ZM19 16v5M16.500 18.500h5"/></svg>',
  sound: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" stroke-linecap="round"><path d="M4 9.500v5h4l5 4.500V5L8 9.500H4ZM16.500 9a4.500 4.500 0 0 1 0 6M19 6.500a8 8 0 0 1 0 11"/></svg>',
  pad: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" stroke-linecap="round"><path d="M7 7h10a5 5 0 0 1 4.800 6.300l-.8 3a2.300 2.300 0 0 1-4 .8L15 15H9l-2 2.100a2.300 2.300 0 0 1-4-.8l-.8-3A5 5 0 0 1 7 7ZM8 9.500v3M6.500 11h3M15.500 11h.01M17.500 11h.01"/></svg>',
  image: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M3 5h18v14H3zM3 16l5-5 4 4 3-3 6 5"/><circle cx="15.500" cy="9" r="1.500"/></svg>',
  copies: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" stroke-linecap="round"><path d="M4 12a8 8 0 1 0 2.500-5.800M4 4v4.500h4.500M12 8v4.500l3 2"/></svg>',
  share: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" stroke-linecap="round"><path d="M12 15V4m-4 4 4-4 4 4M5 12v8h14v-8"/></svg>',
  take: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" stroke-linecap="round"><path d="M12 4v11m-4-4 4 4 4-4M5 14v6h14v-6"/></svg>',
  twice: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M8 8h12v12H8zM16 8V4H4v12h4"/></svg>',
  folder: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M3 6h6l2 2.500h10V19H3V6Z"/></svg>',
  filter: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M4 7h16M7 12h10M10 17h4"/></svg>',
  again: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M20 12a8 8 0 1 1-2.500-5.800M20 4v4.500h-4.500"/></svg>',
  out: '<svg class="nx" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M14 4h6v6M20 4l-9 9M18 14v6H4V6h6"/></svg>',
};

// ------------------------------------------------------------------ the way through the pages
// The pages opened one from another (the last one at the end), each with where it was scrolled to: Back, the phone's or
// the arrow at the top, goes to the last. The bar's four pages begin a new way.
const PH = { way: [], how: '', all: false };
const PH_BAR = [['home', 'Home'], ['mods', 'Mods'], ['data', 'Game data'], ['settings', 'Settings']];
const phHere = () => ({ page: S.page, profile: S.profile, ptab: S.ptab, optTab: S.optTab, modId: S.modId, modFrom: S.modFrom, modTab: S.modTab,
  top: document.querySelector('.main')?.scrollTop || 0 });

function phShow(to, how, top = 0) {
  Object.assign(S, to);
  if (S.page === 'profiles') S.page = 'home';
  delete S.top;
  PH.how = how;
  if (S.page === 'mods') loadMods();
  if (S.page === 'browse') loadCatalog();
  if (S.page === 'mod' && !(S.mod && S.mod.id === S.modId)) loadMod(S.modId);
  render();
  const main = document.querySelector('.main');
  main.scrollTo(0, top);
  if (!document.querySelector('.dlg-bg')) main.focus({ preventScroll: true });
  say(document.querySelector('.main h1')?.textContent || '');
}
// the profile the pages were opened from (its mods looked for), if any
const phFrom = () => PH.way.filter(w => w.page === 'profile').pop()?.profile;
function phOpen(to) { PH.way.push(phHere()); phShow(to, 'fwd'); }
function phBack() {
  const last = PH.way.pop();
  if (last) phShow(last, 'back', last.top);
  else if (S.page === 'home') return false;
  else phShow({ page: 'home' }, 'back');
  return true;
}
// a page asked by its name (app.js's go): one already on the way is gone back to, another opens on top
function phGo(page, profile) {
  if (page === 'profiles' || page === 'home') { PH.way = []; phShow({ page: 'home' }, 'back'); return; }
  const at = PH.way.findIndex(w => w.page === page && (!profile || w.profile === profile));
  if (at >= 0) { const w = PH.way[at]; PH.way.length = at; phShow(w, 'back', w.top); return; }
  if (page === S.page && (!profile || profile === S.profile)) { render(); return; }
  phOpen(profile ? { page, profile, ptab: 'overview' } : { page });
}

// ------------------------------------------------------------------ the pieces
// a page: its title at the top, the way back when there is one, what is done there at the right
function phPage(title, body, { sub = '', tools = '', cls = '' } = {}) {
  const back = PH.way.length || !PH_BAR.some(([k]) => k === S.page || (k === 'mods' && S.page === 'browse'));
  return `<section class="m-page ${cls}"><header class="m-top ${back ? '' : 'root'}">${back ? `<button class="m-ib" data-act="back" aria-label="Back">${PI.back}</button>` : ''}
      <div class="tt"><h1>${title}</h1>${sub ? `<small>${sub}</small>` : ''}</div>${tools}</header><div class="m-body">${body}</div></section>`;
}
const phTool = (act, icon, label, data = '') => `<button class="m-ib" data-act="${act}" ${data} aria-label="${txt(label)}">${icon}</button>`;
const phSec = (title, side = '') => `<h3 class="sec m-sec" aria-level="2">${title}${side}</h3>`;
// a line that opens something: its sign, its name, what it holds now, an arrow
function phLine({ act, data = '', icon = '', pic = '', title, sub = '', badge = '', next = PI.next, cls = '' }) {
  return `<button class="m-line ${cls}" data-act="${act}" ${data}>${icon ? `<span class="ic">${icon}</span>` : pic}<span class="tx"><b>${title}</b>${sub ? `<small>${sub}</small>` : ''}</span>${badge}${next}</button>`;
}
const phLines = (...lines) => `<div class="m-lines">${lines.filter(Boolean).join('')}</div>`;
const phWait = text => `<div class="loading" role="status">${text}</div>`;
const phCover = (p, cls = '') => `<div class="m-pic ${cls}" style="${band(p)}">${coverStill(p) ? `<img src="${coverStill(p)}" alt="">` : ''}</div>`;
// two or three cases side by side, all the width: one of them is in use
const phCases = (act, cases, now, label) => `<div class="m-cases" role="group" aria-label="${esc(label)}">${cases.map(([k, t]) => `<button class="${k === now ? 'on' : ''}" aria-pressed="${k === now}" data-act="${act}" data-t="${esc(k)}">${esc(t)}</button>`).join('')}</div>`;

// A sheet that comes up from the bottom: a title, a few words, lines to choose from ({ v, title, sub, icon, on, tag, red }),
// or any other content. Resolves the line's v; null when it is closed (Back, a touch beside it, drawn down).
function phSheet({ title, text = '', html = '', lines = [], onOpen }) {
  return new Promise(resolve => {
    const bg = document.createElement('div');
    bg.className = 'dlg-bg m-sheet';
    const pick = lines.some(l => 'on' in l);
    bg.innerHTML = `<div class="dlg"><div class="grab" aria-hidden="true"></div><h2>${txt(title)}</h2>${text ? `<p>${txt(text)}</p>` : ''}${html}
      ${lines.length ? `<div class="m-lines">${lines.map((l, i) => l.gap ? '<div class="gap"></div>' : `<button class="m-line ${l.on ? 'on' : ''} ${l.red ? 'red' : ''}" data-i="${i}" ${pick ? `aria-pressed="${!!l.on}"` : ''}>${l.icon ? `<span class="ic">${l.icon}</span>` : ''}
        <span class="tx"><b>${txt(l.title)}</b>${l.sub ? `<small>${txt(l.sub)}</small>` : ''}</span>${l.tag ? `<span class="chip">${txt(l.tag)}</span>` : ''}${l.on ? `<span class="ck">${PI.check}</span>` : ''}</button>`).join('')}</div>` : ''}</div>`;
    const dlg = bg.querySelector('.dlg');
    let release = () => {};
    const done = v => { document.removeEventListener('keydown', key, true); release(); bg.remove(); resolve(v); };
    const key = e => { if (e.key === 'Escape') { e.stopPropagation(); done(null); } };
    bg.addEventListener('click', e => {
      if (e.target === bg) return done(null);
      const b = e.target.closest('[data-i]');
      if (b) done(lines[+b.dataset.i].v);
    });
    phDrawn(dlg, () => done(null));
    document.addEventListener('keydown', key, true);
    document.body.appendChild(bg);
    release = modal(bg);
    dlg.querySelector('.m-line.on')?.scrollIntoView({ block: 'nearest' });
    if (onOpen) onOpen(dlg, done);
  });
}
// a sheet drawn down by its top closes
function phDrawn(dlg, close) {
  let y0 = null, y = 0;
  dlg.addEventListener('touchstart', e => { if (dlg.scrollTop <= 0 && !e.target.closest('input, textarea')) { y0 = e.touches[0].clientY; y = 0; } }, { passive: true });
  dlg.addEventListener('touchmove', e => {
    if (y0 === null) return;
    y = Math.max(0, e.touches[0].clientY - y0);
    if (dlg.scrollTop > 0) { y0 = null; y = 0; }
    dlg.style.transform = y ? `translateY(${y}px)` : '';
  }, { passive: true });
  dlg.addEventListener('touchend', () => { if (y0 === null) return; y0 = null; if (y > 90) close(); else dlg.style.transform = ''; });
}

// ------------------------------------------------------------------ the frame and the pages
function phFrame() {
  const locked = firstRun(), root = PH.way.length ? PH.way[0].page : S.page;
  const on = { browse: 'mods', mod: 'mods', profile: 'home', profiles: 'home', save: 'home' }[root] || root;
  const how = PH.how && !S.keepScroll ? PH.how : '';
  PH.how = '';
  return `<div class="body m-app"><main class="main ${how}" tabindex="-1">${locked ? welcome() : phThePage()}</main>
    <nav class="nav" aria-label="Pages">${PH_BAR.map(([k, l]) => `<button data-act="bar" data-t="${k}" class="${!locked && on === k ? 'on' : ''}" ${!locked && on === k ? 'aria-current="page"' : ''} ${locked ? 'disabled' : ''}>${I[k]}<span>${l}</span></button>`).join('')}</nav></div>${onbOverlay()}`;
}
function phThePage() {
  const p = S.page === 'profile' ? profileById(S.profile) : null;
  if (p) return ({ mods: phProfileMods, patches: phPatches, achievements: phAchievements, options: phOptions, files: phFiles, notes: phNotes, copies: phCopies, picture: phPicture }[S.ptab] || phProfile)(p);
  switch (S.page) {
    case 'mods': return phMods();
    case 'browse': return phBrowse();
    case 'mod': return S.modTab === 'versions' ? phVersions() : phMod();
    case 'data': return phData();
    case 'settings': return phSettings();
    case 'save': return savePage();
  }
  return phHome();
}

// ---- home: the profile played last, ready to go on; the others; the news
function phHome() {
  const P = selected();
  if (S.data.launcher.profilesMissing) return `<section class="m-page m-home"><div class="m-none"><img class="logo" src="${LOGO}" alt="Triforge Trilogy"></div>${foldersGone()}</section>`;
  if (!P)
    return `<section class="m-page m-home"><div class="m-none"><img class="logo" src="${LOGO}" alt="Triforge Trilogy"><h1>No profile yet</h1>
      <p class="muted">A profile holds its own mods, game files and options. Make one to play.</p>
      <button class="btn gold" data-act="new">New profile</button><button class="btn" data-act="importProfile">Import a profile</button></div></section>`;
  if (isLight()) return lightHome(P);
  const stats = [P.frames > 0 ? T(`${time(P.frames)} played`) : null, P.achievements.total ? T(`${P.achievements.done} of ${P.achievements.total} achievements`) : null].filter(Boolean).join(' · ');
  const few = PH.all ? S.data.profiles : S.data.profiles.slice(0, 5);
  const rows = few.map(p => `<div class="m-line prof" data-act="profile" data-p="${esc(p.id)}">${phCover(p)}
      <span class="tx" role="button" tabindex="0"><b>${esc(p.name)}</b><small>${[p.frames > 0 ? time(p.frames) : 'Never played', plural(onMods(p).length, 'mod')].join(' · ')}</small></span>
      <button class="m-ib gold" data-act="play" data-p="${esc(p.id)}" aria-label="Play ${esc(p.name)}" ${!S.data.game || S.data.playing ? 'disabled' : ''}>${I.play}</button></div>`);
  if (few.length < S.data.profiles.length) rows.push(phLine({ act: 'allProfiles', title: `All the profiles (${S.data.profiles.length})`, next: I.down, cls: 'quiet' }));
  const item = n => `<span class="k">${esc(n.kind || 'News')} · ${esc(newsDate(n.date))}</span><b>${esc(n.title)}</b><span class="d">${esc(n.text || '')}</span>`;
  const folds = n => `<div class="m-news fold"><button data-act="newsFold" data-n="${esc(n.title)}" aria-expanded="${newsOpen(n)}"><span class="k">${esc(n.kind || 'News')} · ${esc(newsDate(n.date))}</span><b>${esc(n.title)}</b><span class="d">${esc(n.lead || '')}</span>${I.down}</button>${newsOpen(n) ? newsMore(n) : ''}</div>`;
  const list = S.news || [], some = S.allNews ? list : list.slice(0, 3);
  const news = S.news === null ? '<p class="muted m-say" role="status">Reading the news…</p>'
    : !list.length ? '<p class="muted m-say">No news for now.</p>'
    : some.map(n => newsLists(n).length ? folds(n) : n.link ? `<button class="m-news" data-act="url" data-u="${esc(n.link)}">${item(n)}</button>` : `<div class="m-news" tabindex="-1">${item(n)}</div>`).join('')
      + (some.length < list.length ? phLine({ act: 'allNews', title: 'Older news', next: I.down, cls: 'quiet' }) : '');
  return `<section class="m-page m-home">
    <div class="m-first"><div class="m-cover" data-act="profile" data-p="${esc(P.id)}">${phCover(P, 'full')}${clipCanvas(P, 'herobg')}<div class="shade"></div>
        <img class="logo" src="${LOGO}" alt="Triforge Trilogy"><div class="on"><span class="hello">${T(greeting())} ✦</span><h1><button data-act="profile" data-p="${esc(P.id)}">${esc(P.name)}${PI.next}</button></h1>${stats ? `<small>${stats}</small>` : ''}</div></div>
      <div class="m-go">${playButton(P)}<p class="cont">${continueLine(P)}</p></div></div>
    <div class="m-body m-two"><div>${updateLine()}${phSec('Your profiles')}<div class="m-lines">${rows.join('')}</div>
        <div class="m-duo"><button class="btn" data-act="new">${PI.plus} New profile</button><button class="btn" data-act="importProfile">${PI.take} Import</button></div></div>
      <div>${phSec('News')}<div class="m-lines">${news}</div></div>${versionMark()}</div></section>`;
}

// ---- a profile: its picture, Play, then one line for each thing it holds
function phProfile(p) {
  const A = p.achievements, on = onMods(p).length, off = p.mods.length - on, updates = p.mods.filter(m => m.update).length;
  const rom = p.rom, patched = p.patches.filter(i => i.on);
  const files = filesOf(p), note = (p.notes || '').split('\n').map(l => l.trim()).find(l => l);
  const bad = p.mods.some(m => !m.off && m.loads === false);
  const stats = [p.frames > 0 ? T(`${time(p.frames)} played`) : null, playedAt(p) ? T(`last played ${when(playedAt(p))}`) : T('never played')].filter(Boolean).join(' · ');
  const open = (t, o) => phLine({ act: 'part', data: `data-t="${t}"`, ...o });
  return `<section class="m-page m-prof">
    <div class="m-first"><div class="m-cover">${phCover(p, 'full')}${clipCanvas(p, 'herobg')}<div class="shade"></div>
        <button class="m-ib over" data-act="back" aria-label="Back">${PI.back}</button><button class="m-ib over r" data-act="profileMore" aria-label="More for this profile">${PI.more}</button>
        <div class="on"><h1>${esc(p.name)}</h1><small>${stats}</small></div></div>
      <div class="m-go">${playButton(p)}<p class="cont">${continueLine(p, false)}</p></div></div>
    <div class="m-body m-two"><div>${phSec('The game')}${phLines(
        phLine({ act: 'dataPick', icon: I.data, title: 'Game data', sub: rom ? gameOf(p) : 'Choose the game it plays', badge: rom ? flag(rom.language) : '<span class="chip gold">Choose</span>' }),
        p.canRemake ? phLine({ act: 'remake', icon: I.settings, title: 'How it plays', sub: p.remake ? 'Its first quest, on A Link to the Past\'s engine' : 'The game itself, both quests', badge: `<span class="chip">${p.remake ? 'Remake' : 'Original'}</span>` }) : '',
        open('mods', { icon: I.mods, title: 'Mods', sub: ownMods(p) ? 'Weather, seasons, help in the game' : p.mods.length ? T(`${on} on`) + (off ? ' · ' + T(`${off} off`) : '') : 'None: the original game', badge: bad ? '<span class="chip warn">One will not load</span>' : updates ? `<span class="chip gold">${plural(updates, 'update')}</span>` : '' }),
        open('patches', { icon: I.patch, title: 'Patches', sub: patched.length ? patched.map(i => esc(i.name)).join(', ') : p.patches.length ? 'None is on' : 'A translation, another look for Link…' }),
        open('options', { icon: I.settings, title: 'Game options', sub: 'Touch screen, picture, sound, controls' }))}</div>
      <div>${phSec('Your adventure')}${phLines(
        open('files', { icon: I.saves, title: 'Game files', sub: files.length ? files.map(f => esc(fileName(f))).join(', ') : 'None yet' }),
        open('achievements', { icon: p.retro ? CUP : I.ach, title: p.retro ? 'RetroAchievements' : 'Achievements', sub: p.retro && p.retro.state !== 'ok' ? retroWhy(p)[0] : A.total ? `${A.done} of ${A.total}<span class="bar"><i style="width:${A.done / A.total * 100}%"></i></span>` : 'None yet' }),
        open('copies', { icon: PI.copies, title: 'Backups', sub: p.copies.length ? `Last one ${when(p.copies[0].at)}` : 'None yet' }),
        open('notes', { icon: I.texts, title: 'My notes', sub: note ? esc(note) : 'Where you are, what is next…' }),
        p.moments.length ? open('picture', { icon: PI.image, title: 'Picture', sub: esc(SCENES[p.cover] || 'Choose one') }) : '')}</div></div></section>`;
}

const phOf = p => esc(p.name);
function phFiles(p) {
  return phPage('Game files', `<div class="pf-files">${fileCards(p)}</div>
    ${phSec('On this phone')}${phLines(phLine({ act: 'saves.export', icon: PI.share, title: 'Export the game files…', sub: 'Keep them elsewhere, or play them on a computer', next: '' }),
      phLine({ act: 'saves.import', icon: PI.take, title: 'Import game files…', sub: 'They take the place of these', next: '' }))}
    ${p.rom?.nes ? '' : phSec('Emulators') + phLines(phLine({ act: 'emuImport', icon: PI.take, title: 'Import from an emulator…', sub: 'Its .srm file, or most save states', next: '' }),
      phLine({ act: 'emuExport', icon: PI.share, title: 'Export for an emulator…', sub: 'These game files as an .srm', next: '' }))}`, { sub: phOf(p) });
}
function phNotes(p) {
  return phPage('My notes', `<textarea id="notes" aria-label="My notes" spellcheck="false" placeholder="Anything you want to remember: where you are, what's next, a seed to try...">${esc(p.notes)}</textarea>`,
    { sub: phOf(p), cls: 'm-notes', tools: '<span class="saved" id="saved">✓ Saved</span>' });
}
function phCopies(p) {
  const rows = p.copies.map(c => phLine({ act: 'copyBack', data: `data-c="${esc(c.name)}"`, icon: PI.copies, title: `${when(c.at).replace(/^./, x => x.toUpperCase())}`, sub: size(c.bytes) }));
  return phPage('Backups', `<button class="btn gold wide" data-act="backup.make">Back up now</button>
    <p class="muted m-say">${S.data.launcher.copyBeforeGame ? 'The game files are also copied before each game.' : 'The game files are copied only when you ask (Settings can do it before each game).'}</p>
    ${rows.length ? phSec('Bring one back') + phLines(...rows) : ''}`, { sub: phOf(p) });
}
function phPicture(p) {
  return phPage('Picture', `<div class="m-pics">${p.moments.map(m => `<button class="cov ${m.scene === p.cover ? 'on' : ''}" aria-pressed="${m.scene === p.cover}" data-act="cover" data-s="${esc(m.scene)}"><img src="${m.still}" alt=""><span>${esc(SCENES[m.scene] || m.scene)}</span></button>`).join('')}</div>
    <p class="muted m-say">Moments of your own game, pictured while you play.</p>`, { sub: phOf(p) });
}

// ---- a profile's mods: each with its switch; a touch on one says what it is and what can be done
function phProfileMods(p) {
  if (ownMods(p)) return phOptions(p, 'MODS');
  askMenu();
  const own = menuLines().map(([group, list]) => phSec(group) + `<div class="m-lines">${list.map(x => `<div class="m-line mod" data-act="${modIn(p, x.id) ? 'modMore' : 'openMod'}" data-m="${esc(modIn(p, x.id)?.folder || '')}" data-id="${esc(x.id)}"><span class="tx" role="button" tabindex="0"><b>${menuTitle(x)}</b><small>${menuSub(x)}</small>${menuState(p, x)}</span>${menuSwitch(p, x)}</div>`).join('')}</div>`).join('');
  const updates = p.mods.filter(m => m.update).length, bad = p.mods.filter(m => !m.off && m.loads === false);
  const rows = p.mods.filter(m => !inMenu(m)).map(m => `<div class="m-line mod ${m.off ? 'off' : ''}" data-act="modMore" data-m="${esc(m.folder)}">${m.icon ? `<img class="ic px" src="${esc(m.icon)}" alt="">` : '<span class="ic noic"></span>'}
      <span class="tx" role="button" tabindex="0"><b>${esc(m.name)}</b><small>${esc(m.version || '')}${m.author ? ` · ${esc(m.author)}` : ''}</small>${m.loads === false ? notFor(m) : m.offWith ? offWith(m) : m.update ? `<span class="chip gold">Update: ${esc(m.update)}</span>` : m.waits ? waitsChip(m) : m.kept ? '<span class="chip">Kept at this version</span>' : ''}</span>
      <button class="tgl ${m.off ? '' : 'on'}" role="switch" aria-checked="${!m.off}" aria-label="${esc(m.name)}" data-act="mod.toggle" data-m="${esc(m.folder)}"></button></div>`).join('');
  const warn = badMods(bad);
  return phPage('Mods', `${warn}${updates ? `<button class="btn gold wide" data-act="modsUpdateAll">Update ${updates === 1 ? esc(p.mods.find(m => m.update).name) : `all (${updates})`}</button>` : ''}${own}${rows ? phSec('Other mods') + `<div class="m-lines">${rows}</div>` : ''}
      <button class="btn wide" data-act="findMods">${PI.plus} Add mods</button>`, { sub: phOf(p) });
}

// ---- its patches: each with its switch; a touch on one says what it changes and what can be done
function phPatches(p) {
  const no = noPatchHere(p), guide = phLine({ act: 'url', data: `data-u="${PATCH_GUIDE}"`, icon: I.log, title: 'What works, and what does not' });
  const rows = p.patches.map(i => `<div class="m-line mod ${i.on ? '' : 'off'}" data-act="patchMore" data-k="${esc(i.id)}"><span class="ic noic pic">${patchIcon(i)}</span>
      <span class="tx" role="button" tabindex="0"><b>${esc(i.name)}</b><small>${esc(i.label)} · ${esc(partsOf(i.changed))}</small>${i.on ? patchNotes(i).map(t => `<small class="pn">${esc(t)}</small>`).join('') : ''}</span>
      <button class="tgl ${i.on ? 'on' : ''}" role="switch" aria-checked="${i.on}" aria-label="${esc(i.name)}" data-act="patch.toggle" data-k="${esc(i.id)}"></button></div>`).join('');
  const add = no ? `<p class="muted m-say">${no}</p>` : `<button class="btn wide" data-act="dataPatch">${PI.plus} Add a patch…</button>`;
  return phPage('Patches', p.patches.length ? `<div class="m-lines">${rows}</div>${p.patches.length > 1 ? `<p class="muted m-say">${PATCH_ORDER}</p>` : ''}${add}${phLines(guide)}`
    : `<div class="m-none"><h2>No patch in this profile</h2><p class="muted">A patch is a file made by fans that changes the game: a translation, another look for Link, other maps. Add several if you like, and turn each one on or off. Your ROM is never changed.</p>${no ? add : '<button class="btn gold" data-act="dataPatch">Add a patch…</button>'}</div>${phLines(guide)}`, { sub: phOf(p) });
}

// ---- a profile's achievements
function phAchievements(p) {
  const id = p.id, page = body => phPage('Achievements', body, { sub: phOf(p) });
  if (S.achFor !== id) setTimeout(() => loadAch(id));
  const A = S.ach;
  if (!A || S.achFor !== id) return page(phWait('Reading the achievements…'));
  if (A.error) return page(`<p class="m-say">${esc(A.error)}</p>`);
  if (p.retro) return page(achPick(p) + phRetro(p));
  if (!A.list.length) return page(achPick(p) + '<div class="m-none"><h2>No achievement yet</h2><p class="muted">The game lists them the first time this profile is played: press Play, then come back.</p></div>');
  const src = A.sources.find(s => s.id === S.achSource) || null;
  const mine = A.list.filter(a => !src || a.source === src.id), done = mine.filter(a => a.at).length;
  const list = mine.filter(a => S.achShow === 'all' || (S.achShow === 'done' ? a.at : !a.at));
  list.sort((x, y) => (y.at ? 1 : 0) - (x.at ? 1 : 0) || (y.at || '').localeCompare(x.at || ''));
  const rows = list.map(a => {
    const secret = a.hidden && !a.at;
    const more = a.at ? `<span class="when">${a.clean ? '★ ' : ''}${when(a.at).replace(/ \d\d:\d\d$/, '')}${a.files.length ? ` · file ${a.files.join(', ')}` : ''}</span>`
      : a.goal ? `<span class="prog"><span class="bar"><i style="width:${Math.min(100, a.progress / a.goal * 100)}%"></i></span>${a.progress} / ${a.goal}</span>` : '';
    return `<div class="m-line ach ${a.at ? '' : 'lock'}">${TRI(!!a.at)}<span class="tx"><b>${secret ? '???' : esc(a.name)}</b><small>${secret ? 'A secret, until it is earned.' : esc(a.description || '')}</small>${more}</span></div>`;
  }).join('') || '<p class="muted m-say">None here.</p>';
  return page(`${achPick(p)}<div class="m-sum">${ring(done, mine.length, 76)}<div><b>${done} of ${mine.length}</b><small class="muted">★ earned without save states or turbo</small></div></div>
    ${A.sources.length > 1 ? phLines(phLine({ act: 'achFrom', icon: PI.filter, title: src ? esc(src.name) : 'The game and its mods', sub: 'Where they come from', next: I.down })) : ''}
    ${phCases('achCase', [['all', 'All'], ['done', 'Earned'], ['todo', 'To earn']], S.achShow, 'Which ones')}<div class="m-lines">${rows}</div>`);
}

// (RetroAchievements: app.js says how it goes and what helps)
function phRetro(p) {
  const A = S.ach, R = p.retro;
  if (R.state === 'unread' && S.retroBusy) return retroMods(p) + phWait('Reading your RetroAchievements…');
  if (R.state !== 'ok') { const [name, text, buttons] = retroWhy(p); return `${retroMods(p)}<div class="m-none"><h2>${name}</h2>${text ? `<p class="muted">${esc(text)}</p>` : ''}${buttons}</div>`; }
  const done = A.list.filter(a => a.done).length;
  const rows = retroList().map(a => `<div class="m-line ach ra ${a.done ? '' : 'lock'}">${sitePic(a.badge, 'badge')}<span class="tx"><b>${esc(a.name)}</b><small>${esc(a.description)}</small><span class="when">${a.done ? `${retroDay(a)} · ` : ''}${pointsOf(a.points)}</span></span></div>`).join('') || '<p class="muted m-say">None here.</p>';
  return `${retroMods(p)}<div class="m-sum">${ring(done, A.list.length, 76)}<div><b>${done} of ${A.list.length}</b><small class="muted">${T(`${count(A.pointsDone)} of ${count(A.points)} points`)}</small><small class="muted">In casual mode: save states are allowed</small></div></div>
    ${retroAccount()}${S.retroError ? `<div class="notice" role="status">${txt(S.retroError)}</div>` : ''}
    ${phCases('achCase', [['all', 'All'], ['done', 'Earned'], ['todo', 'To earn']], S.achShow, 'Which ones')}<div class="m-lines">${rows}</div>
    ${phLines(phLine({ act: 'url', data: `data-u="${esc(R.page || '')}"`, icon: CUP, title: 'This game on retroachievements.org', next: PI.out }))}`;
}

// ---- a profile's game options: the subjects, then a page for each
const PH_OPT = {
  'TOUCH': [PI.touch, 'The buttons on the screen, vibration'], 'VIDEO': [PI.video, 'The picture, its shape, its speed'], 'HD EFFECTS': [PI.hd, 'Water, lights, shadows, the map'],
  'AUDIO': [PI.sound, 'Volume, music, sound effects'], 'CONTROLS': [PI.pad, 'A controller, the stick'], 'SYSTEM': ['tools', 'Saving, speed, comfort'], 'GAME FILE': ['saves', 'How a new game file begins'] };   // (a name: one of app.js's signs)
// a text whose lines were cut for a wide page: its paragraphs whole again (a short line ends one; a list, a title's rule stay)
const phReflow = text => text.replace(/\r/g, '').replace(/^(?![-=*]{4})(.{56,})\n(?=[^\s\-=*•])/gm, '$1 ');
const phOptIcon = tab => { const i = (PH_OPT[tab] || ['settings'])[0]; return I[i] || i; };
const phOpt = key => S.opt.tabs.find(t => t.tab === S.optTab).settings.find(s => s.key === key);
const phChanged = t => t.settings.filter(s => s.original >= 0 && s.current !== s.original).length;
function phOptions(p, only) {
  if (only) S.optTab = only;
  const id = p.id, page = (t, body, tools) => phPage(t, body, { sub: phOf(p), tools: `<span class="saved ${S.optSaved ? 'on' : ''}" id="optsaved">✓ Saved</span>${tools || ''}` });
  if (S.optFor !== id && !S.optBusy) setTimeout(() => loadOptions(id));
  if (S.optError && S.optFor === id) return page('Game options', `<p class="m-say">${txt(S.optError)}</p>`);
  if (!S.opt || S.optFor !== id) return page('Game options', phWait("Reading the game's options…"));
  const tab = S.opt.tabs.find(t => t.tab === S.optTab);
  if (!tab)
    return page('Game options', phLines(...TAB_ORDER.map(k => S.opt.tabs.find(t => t.tab === k)).filter(Boolean).map(t => phLine({ act: 'optOpen', data: `data-t="${esc(t.tab)}"`,
      icon: phOptIcon(t.tab), title: esc(TAB_NAMES[t.tab] || t.tab), sub: esc((PH_OPT[t.tab] || ['', ''])[1]) }))));
  let rows = '', group = null;
  for (const s of tab.settings) {
    if (s.group !== group) { group = s.group; if (group) rows += phSec(esc(group)); }
    if (s.cards) { rows += optCards(s) + `<p class="m-say">${esc(s.choiceHelp[s.current])}</p>`; continue; }
    const changed = s.original >= 0 && s.current !== s.original;
    const name = `<b>${esc(s.label)}${changed ? '<i class="dot" title="Not the original game\'s"></i>' : ''}</b>${s.restart ? '<small>At the next start</small>' : ''}`;
    rows += isToggle(s)
      ? `<div class="m-set"><button class="lab" data-act="optAbout" data-k="${esc(s.key)}" aria-label="${esc(s.label)}: what it does">${name}</button>
          <div class="seg2" role="group" aria-label="${esc(s.label)}">${[0, 1].map(v => `<button class="${s.current === v ? 'on' : ''}" aria-pressed="${s.current === v}" data-sv="${v}" ${s.current !== v ? `data-act="optToggle" data-k="${esc(s.key)}"` : ''}>${v ? 'On' : 'Off'}</button>`).join('')}</div></div>`
      : `<button class="m-set" data-act="optAbout" data-k="${esc(s.key)}"><span class="lab">${name}</span><span class="val"><span>${esc(s.choices[s.current])}</span>${I.down}</span></button>`;
  }
  return page(esc(TAB_NAMES[tab.tab] || tab.tab), `<div class="m-sets">${rows}</div>
    ${tab.settings.some(s => s.original >= 0) ? `<button class="btn wide" data-act="optReset" ${phChanged(tab) ? '' : 'disabled'}>Back to the original game's</button>` : ''}`);
}
// a setting's sheet: what it does, then its choices (a scale of percents: a slider, that applies when it is let go)
async function phSetting(s) {
  const scale = s.bar, own = s.choiceHelp || {}, notes = [s.restart ? 'Takes effect when the game restarts.' : null, scale && s.original >= 0 ? `Original game: ${s.choices[s.original]}.` : null].filter(Boolean);
  const text = [s.help, ...notes].filter(Boolean).join('\n');
  if (scale) {
    await phSheet({ title: s.label, text, html: `<div class="m-scale"><output>${esc(s.choices[s.current])}</output><input type="range" min="0" max="${s.choices.length - 1}" step="1" value="${s.current}" aria-label="${esc(s.label)}"></div>`,
      onOpen(dlg) {
        const r = dlg.querySelector('input'), o = dlg.querySelector('output');
        const fill = () => { r.style.setProperty('--f', r.value / r.max * 100 + '%'); o.textContent = s.choices[+r.value]; r.setAttribute('aria-valuetext', s.choices[+r.value]); };
        r.addEventListener('input', fill); r.addEventListener('change', () => choose(S.optTab, s.key, +r.value)); fill();
      } });
    return;
  }
  const v = await phSheet({ title: s.label, text, lines: s.choices.map((c, i) => ({ v: i, title: c, sub: own[i] && own[i] !== s.help ? own[i] : '', on: i === s.current, tag: i === s.original ? 'Original game' : '' })) });
  if (v !== null) choose(S.optTab, s.key, v);
}

// ---- the mods of this phone, and the catalogue
const phModsHead = (on, tools = '') => [`Mods`, phCases('modsCase', [['mods', 'My mods'], ['browse', 'Browse']], on, 'Mods'), tools];
const phModRow = (m, act, badge) => `<button class="m-line mod" data-act="${act}" data-id="${esc(m.id)}">${m.icon ? `<img class="ic px" src="${esc(m.icon)}" alt="">` : '<span class="ic noic"></span>'}
    <span class="tx"><b>${esc(m.name)}</b><small>${esc(m.version || '')}${m.author ? ` · ${esc(m.author)}` : ''}${m.downloads ? ` · ${plural(m.downloads, 'download')}` : ''}</small>${m.description ? `<span class="d">${esc(m.description)}</span>` : ''}${badge ? `<span class="fl">${badge}</span>` : ''}</span>${PI.next}</button>`;
function phMods() {
  const [title, cases] = phModsHead('mods'), tools = phTool('addMods', PI.plus, 'Add a .tfmod file');
  if (!S.mods) return phPage(title, cases + phWait('Reading the mods…'), { tools });
  if (!S.mods.length)
    return phPage(title, `${cases}<div class="m-none"><h2>No mod yet</h2><p class="muted">Find mods in Browse, or add a .tfmod file you already have.</p>
      <button class="btn gold" data-act="modsCase" data-t="browse">Browse mods</button><button class="btn" data-act="addMods">Add a .tfmod file</button></div>`, { tools });
  const hasUpdate = m => !!m.newer || m.profiles.some(p => p.update) || !!m.waits, updates = S.mods.filter(hasUpdate).length, only = S.modFilter === 'updates' && updates;
  const all = S.mods.filter(updatable);
  const q = S.modSearch.trim().toLowerCase();
  const list = S.mods.filter(m => (!only || hasUpdate(m)) && (!q || (m.name + ' ' + (m.author || '') + ' ' + (m.tags || []).join(' ') + ' ' + (m.description || '')).toLowerCase().includes(q)));
  const rows = list.map(m => phModRow(m, 'openMod', [m.loads === false ? notFor(m) : '', m.newer || m.profiles.some(p => p.update) ? `<span class="chip gold">Update${m.newer ? `: ${esc(m.newer)}` : ' available'}</span>` : '', waitsChip(m),
    m.profiles.length ? `<span class="chip">In ${m.profiles.length > 2 ? plural(m.profiles.length, 'profile') : m.profiles.map(p => esc(p.name)).join(', ')}</span>` : '<span class="chip">In no profile</span>'].join(''))).join('');
  return phPage(title, `${cases}${S.mods.length > 6 ? `<input type="text" id="modsearch" aria-label="Search my mods" placeholder="Search my mods…" value="${esc(S.modSearch)}">` : ''}
    ${all.length ? `<button class="btn gold wide" data-act="modsUpdateEverywhere">Update ${all.length === 1 ? esc(all[0].name) : `all (${all.length})`}</button>` : ''}
    ${updates ? phLines(phLine({ act: 'onlyUpdates', icon: PI.again, title: only ? 'Show all the mods' : plural(updates, 'update') + ' available', next: only ? '' : PI.next, cls: only ? 'quiet' : '' })) : ''}
    <div class="m-lines">${rows || '<p class="muted m-say" role="status">None by that name.</p>'}</div>`, { tools });
}
function phBrowse() {
  const C = S.catalog, [title, cases] = phModsHead('browse');
  const tools = phTool('catRefresh', PI.again, 'Read the catalogue again', S.catBusy ? 'disabled' : '');
  if (!C) return phPage(title, cases + phWait('Reading the catalogue…'));
  const none = (t, d, b = '') => phPage(title, `${cases}<div class="m-none"><h2>${t}</h2><p class="muted">${d}</p>${b}</div>`, { tools });
  if (C.problem && !C.known) return none('The catalogue cannot be read', esc(C.problem));
  if (!C.known) return none('The catalogue could not be reached', 'Check your internet connection, then try again. The mods you already have still work.', `<button class="btn gold" data-act="catRefresh" ${S.catBusy ? 'disabled' : ''}>${S.catBusy ? 'Reading…' : 'Try again'}</button>`);
  if (!C.mods.length) return none('No mod in the catalogue yet', 'Mods appear here when their authors publish them.');
  const kinds = catKinds(C), tag = kinds.includes(S.catTag) ? S.catTag : '', q = S.catSearch.trim().toLowerCase();
  const list = C.mods.filter(m => (!tag || kindsOf(m).includes(tag)) && (!q || (m.name + ' ' + (m.author || '') + ' ' + (m.tags || []).join(' ') + ' ' + (m.description || '')).toLowerCase().includes(q)));
  const rows = catSorted(C, list).map(m => { const st = catState(m); return phModRow(m, 'openCat', st ? `<span class="chip ${st[0]}">${st[1]}</span>` : ''); }).join('');
  return phPage(title, `${cases}${C.offline ? `<div class="notice" role="status">${C.problem ? esc(C.problem) : 'The catalogue could not be reached: this is the list as it was last read.'}</div>` : ''}
    <div class="m-find"><input type="text" id="catsearch" aria-label="Search the catalogue" placeholder="Search…" value="${esc(S.catSearch)}">
      ${kinds.length ? `<button class="btn ${tag ? 'gold' : ''}" data-act="catKind" aria-label="Kind of mod: ${esc(tag || 'all')}">${PI.filter}<span>${esc(tag || 'All')}</span></button>` : ''}</div>
    <button class="m-order" data-act="catOrder" aria-label="Order: ${CAT_SORTS.find(x => x[0] === catOrder(C))[1]}">${CAT_SORTS.find(x => x[0] === catOrder(C))[1]}${I.down}</button>
    <div class="m-lines">${rows || '<p class="muted m-say" role="status">None by that name.</p>'}</div>
    <p class="muted m-say">Mods are published by their authors. A mod is a program: install mods from people you trust.</p>`, { tools });
}

// ---- a mod's page
function phMod() {
  const m = S.mod;
  if (!m) return phPage('Mod', phWait('Reading the mod…'));
  if (m.error) return phPage('Mod', `<p class="m-say">${esc(m.error)}</p>`);
  const newer = m.inLibrary && m.latest && cmpVersion(m.latest, m.version) > 0 ? m.latest : null;
  const from = m.inLibrary ? ORIGINS[m.origin] || '' : m.inCatalogue ? 'From the catalogue' : '';
  const needs = (m.needs || []).map(n => esc(n.name) + (n.min ? ` ${esc(n.min)}` : '') + (n.inLibrary || n.inCatalogue ? '' : ' (not in the catalogue)')).join(', ');
  const kv = [['Version', esc(m.version || '')], ['Author', esc(m.author || '')], ['Needs', needs], ['License', esc(m.license || '')], ['Size', m.bytes ? size(m.bytes) : ''], ['Downloads', m.downloads ? count(m.downloads) : ''], ['Comes from', from]].filter(x => x[1]);
  const shots = m.screenshots.length ? `<div class="m-pics">${m.screenshots.map((s, i) => `<button class="shot" data-act="zoom" data-i="${i}" aria-label="Picture ${i + 1}, bigger"><img src="${s}" alt=""></button>`).join('')}</div>` : '';
  const versions = (m.versions || []).length, news = m.builtHere ? '' : modNews(m, newer);
  return phPage('Mod', `${m.banner ? `<img class="m-banner px" src="${m.banner}" alt="">` : ''}
    <div class="m-id">${m.icon ? `<img class="ic px" src="${m.icon}" alt="">` : m.remote && m.remote.icon ? '<img class="ic px" id="micon" alt="" hidden>' : ''}<div><b>${esc(m.name)}</b><small>${m.author ? `by ${esc(m.author)}` : ''}</small>
      <div class="tags">${(m.tags || []).map(t => `<span class="chip">${esc(t)}</span>`).join('')}</div></div></div>
    ${m.inLibrary || m.inCatalogue ? `<button class="btn gold wide" data-act="install" data-id="${esc(m.id)}">${esc(installLabel(m, newer))}</button>${installedIn(m)}` : ''}
    ${badMod(m, newer)}
    ${news ? `<button class="m-news" data-act="versions"><b>What is new</b>${news}</button>` : ''}
    ${m.description ? `<p class="desc selectable">${esc(m.description)}</p>` : ''}${shots}
    ${versions && !m.builtHere ? phLines(phLine({ act: 'versions', icon: PI.copies, title: 'Versions', sub: versions === 1 ? 'What is new in it' : T(`${versions}, with what is new in each`) })) : ''}
    ${phSec('About')}<dl class="m-kv">${kv.map(([k, v]) => `<dt>${k}</dt><dd>${v}</dd>`).join('')}</dl>
    ${phLines(m.website ? phLine({ act: 'url', data: `data-u="${esc(m.website)}"`, icon: I.browse, title: 'Website', next: PI.out }) : '', m.repository ? phLine({ act: 'url', data: `data-u="${esc(m.repository)}"`, icon: I.log, title: 'Its source code', next: PI.out }) : '')}
    ${m.inCatalogue ? '<p class="muted m-say">A mod is a program. The catalogue lists what authors publish; it does not check their code. Install mods from people you trust.</p>' : ''}
    ${m.inLibrary ? '<button class="btn red wide" data-act="libRemove">Remove from this phone…</button>' : ''}`);
}
function phVersions() {
  const m = S.mod;
  if (!m || m.error) return phMod();
  const rows = (m.versions || []).map(v => `<div class="m-ver"><div class="vh"><b>${esc(v.version)}</b><small>${[v.date ? esc(newsDate(v.date)) : null, v.size ? size(v.size) : null].filter(Boolean).join(' · ')}</small></div>
      ${v.loads === false || v.inLibrary ? `<div class="fl">${v.loads === false ? notFor(v) : ''}${v.inLibrary ? '<span class="chip teal">On this phone</span>' : ''}</div>` : ''}
      ${v.changes ? `<div class="changes selectable">${notesText(v.changes)}</div>` : ''}
      ${v.inLibrary || v.inCatalogue ? `<button class="btn" data-act="install" data-id="${esc(m.id)}" data-v="${esc(v.version)}">Install ${esc(v.version)}…</button>` : ''}</div>`).join('');
  return phPage('Versions', `<p class="muted m-say">Installing an older version keeps a profile at that version: useful to join a multiplayer game that plays it.</p>${rows}`, { sub: esc(m.name) });
}

// ---- the game data
function phData() {
  const rows = S.data.roms.map(r => `<div class="m-line" role="button" tabindex="0" data-act="dataMore" data-r="${esc(r.sha1)}">${flag(r.language)}<span class="tx"><b>${esc(r.name)}</b>
      <small>${txt(dataKind(r))} · ${esc(langName(r.language))} · ${size(r.bytes)}</small><small>${r.usedBy.length ? `Played by ${r.usedBy.map(esc).join(', ')}` : 'In no profile'}</small></span><span class="mr">${PI.more}</span></div>`).join('');
  return phPage('Game data', `<p class="muted m-say">The game itself, made from your own ROM. Each profile plays one.</p><div class="m-lines">${rows}</div>
    <button class="btn gold wide" data-act="dataAdd">${PI.plus} Add game data</button><button class="btn wide" data-act="dataShared">Add a shared game…</button>
    <p class="muted m-say">A shared game (.tfgame) is made by someone with the GD Editor: it is played with your own ROM.</p>`);
}

// ---- the launcher's settings
const PH_START = [['home', 'Home'], ['profile', 'The last profile']];
function phSettings() {
  const L = S.data.launcher;
  const toggle = (key, label, help) => `<div class="m-set"><span class="lab"><b>${label}</b>${help ? `<small>${help}</small>` : ''}</span><div class="seg2" role="group" aria-label="${label}">${[false, true].map(v => `<button class="${!!L[key] === v ? 'on' : ''}" aria-pressed="${!!L[key] === v}" data-sv="${v}" ${!!L[key] !== v ? `data-act="lset" data-k="${key}"` : ''}>${v ? 'On' : 'Off'}</button>`).join('')}</div></div>`;
  const value = (act, label, now) => `<button class="m-set" data-act="${act}"><span class="lab"><b>${label}</b></span><span class="val"><span>${esc(now)}</span>${I.down}</span></button>`;
  const web = (icon, title, u) => phLine({ act: 'url', data: `data-u="${esc(u)}"`, icon, title, next: PI.out });
  return phPage('Settings', `<div class="m-two"><div>${phSec('Backups')}<div class="m-sets">${toggle('copyBeforeGame', 'Back up before each game')}${value('copiesKept', 'Kept for each profile', String(L.copiesKept))}</div>
      ${phSec('The launcher')}<div class="m-sets">${value('startPage', 'Opens on', (PH_START.find(x => x[0] === L.startPage) || PH_START[0])[1])}${toggle('reduceMotion', 'Reduce motion', 'No animation in the launcher')}${value('language', 'Language', languageName())}</div>
      ${phSec('Look')}<div class="m-sets">${value('style', 'Style', T(LOOKS.find(x => x[0] === L.style)?.[1] || 'Classic'))}${['classic', 'light'].includes(L.style) ? '' : toggle('moving', 'Moving backgrounds', 'In the cards. Off is lighter for a weak device') + (L.moving ? toggle('cardEffects', 'Additional effects in cards', 'Stars, lightning or fireflies, each with its style') : '') + value('letters', 'Letters', T(LETTERS.find(x => x[0] === L.letters)?.[1] || 'Triforge'))}</div>
      ${onTv() ? '' : `${phSec('Your profiles’ folder')}<div class="m-sets">${L.profilesShared
        ? `<button class="m-set" data-act="lfolder" data-text="profiles"><span class="lab"><b>A folder you chose</b><small class="path">${esc(placeWords(L.profilesFolder))}</small></span></button>` : ''}
        <button class="m-set" data-act="profFolder"><span class="lab"><b>Another folder…</b><small>One your other apps see too. An app that copies files between your devices can then carry your saves</small></span></button>
        ${L.profilesShared ? '<button class="m-set" data-act="profOwn"><span class="lab"><b>Back in the app…</b></span></button>' : ''}</div>`}
      ${phSec('Removed profiles and mods')}<div class="m-sets"><button class="m-set" data-act="emptyDeleted" ${L.deletedCount ? '' : 'disabled'}><span class="lab"><b>${L.deletedCount ? 'Delete for good…' : 'None'}</b>${L.deletedCount ? `<small>${plural(L.deletedCount, 'item')}, ${size(L.deletedBytes)}</small>` : ''}</span></button></div></div>
    <div>${phSec('RetroAchievements')}${L.retro ? retroAccount() : `<div class="m-sets"><button class="m-set" data-act="retroLogin"><span class="lab"><b>Log in…</b><small>Your account on retroachievements.org</small></span></button></div>`}
      <p class="muted m-say">Each profile chooses its achievements, Triforge's or these, on its Achievements page.</p>
      ${phSec('About')}<div class="m-about"><img src="${LOGO}" alt="Triforge Trilogy"><div><b>Triforge Trilogy ${esc(L.version || '')}${trialMark()}</b>${CREDIT}<small class="muted">${S.update ? '' : S.news !== null ? 'No newer version announced' : ''}</small></div></div>${updateLine()}
      ${phLines(web(I.file, 'Guides', L.links.wiki), web(I.browse, 'Project page', L.links.github),
        phLine({ act: 'saveLog', icon: I.log, title: 'Save the game\'s log…', sub: 'What the game wrote of its last run, to send with a report', next: '' }),
        L.license ? phLine({ act: 'license', data: 'data-text="license"', icon: I.log, title: 'License' }) : '', L.notices ? phLine({ act: 'license', data: 'data-text="notices"', icon: I.log, title: 'Other licenses' }) : '')}</div></div>`);
}

// ------------------------------------------------------------------ what the phone's own lines do (the others: app.js's ACTS)
const PHONE_ACTS = {
  back() { phBack(); },
  bar(el) { const t = el.dataset.t; if (!PH.way.length && S.page === t) { document.querySelector('.main').scrollTo({ top: 0, behavior: 'smooth' }); return; } PH.way = []; phShow({ page: t }, ''); },
  profile(el) { phOpen({ page: 'profile', profile: el.dataset.p, ptab: 'overview' }); },
  part(el) { phOpen({ ptab: el.dataset.t, optTab: null }); },
  optOpen(el) { phOpen({ optTab: el.dataset.t }); },
  async saveLog() { const f = await run('log.save', {}); if (f) toast(`Saved as ${f}`); },
  optAbout(el) { const s = phOpt(el.dataset.k); if (s) phSetting(s); },
  versions() { phOpen({ modTab: 'versions' }); },
  allProfiles() { PH.all = true; S.keepScroll = true; render(); },
  modsCase(el) { if (S.page !== el.dataset.t) phShow({ page: el.dataset.t }, ''); },
  onlyUpdates() { S.modFilter = S.modFilter === 'updates' ? 'all' : 'updates'; render(); },
  achCase(el) { S.achShow = el.dataset.t; S.keepScroll = true; render(); },
  async findMods() {
    const v = await phSheet({ title: 'Add mods', lines: [{ v: 'browse', title: 'Browse the catalogue', sub: 'Mods published by their authors', icon: I.browse }, { v: 'mods', title: 'My mods', sub: 'The ones already on this phone', icon: I.mods }, { v: 'file', title: 'A .tfmod file…', icon: PI.take }] });
    if (v === 'file') ACTS.addMods(); else if (v) phOpen({ page: v });
  },
  async profileMore() {
    const v = await phSheet({ title: profileById(S.profile).name, lines: [{ v: 'rename', title: 'Rename', icon: I.pen }, { v: 'duplicate', title: 'Duplicate', icon: PI.twice }, { v: 'share', title: 'Share…', icon: PI.share },
      { v: 'folder', title: folderWords(), icon: PI.folder }, { gap: true }, { v: 'delete', title: 'Delete this profile…', icon: I.trash, red: true }] });
    if (v) ACTS[v]();
  },
  async dataPick() {
    if (S.data.playing) return;
    const p = profileById(S.profile), roms = S.data.roms;
    const v = await phSheet({ title: 'Game data', text: 'The game this profile plays.', lines: [...roms.map(r => ({ v: r.sha1, title: r.name, sub: dataKind(r), icon: flag(r.language), on: !!p.rom && p.rom.sha1 === r.sha1 })),
      { gap: true }, { v: '+', title: 'Add game data…', icon: PI.plus }, { v: '*', title: 'Add a shared game…', icon: PI.take }] });
    if (v === '+') ACTS.dataAdd(); else if (v === '*') ACTS.dataShared();
    else if (v && !(p.rom && p.rom.sha1 === v)) { S.keepScroll = true; await useRom(p, v); }
  },
  async dataMore(el) {
    const r = S.data.roms.find(x => x.sha1 === el.dataset.r);
    const v = await phSheet({ title: r.name, lines: [{ v: 'dataRename', title: 'Rename', icon: I.pen }, { v: 'dataRemove', title: 'Remove…', icon: I.trash, red: true }] });
    if (v) ACTS[v](el);
  },
  async patchMore(el) {
    const list = profileById(S.profile).patches, n = list.findIndex(x => x.id === el.dataset.k), i = list[n];
    const v = await phSheet({ title: i.name, text: partsOf(i.changed), lines: [n > 0 ? { v: 'patch.up', title: 'Higher', icon: I.up } : null, n < list.length - 1 ? { v: 'patch.down', title: 'Lower', icon: I.down } : null,
      { v: 'patch.name', title: 'Rename', icon: I.pen }, { v: 'patch.remove', title: 'Remove from this profile…', icon: I.trash, red: true }].filter(Boolean) });
    if (v) await ACTS[v](el);
  },
  async modMore(el) {
    const m = profileById(S.profile).mods.find(x => x.folder === el.dataset.m);
    const v = await phSheet({ title: `${m.name} ${m.version || ''}`, text: m.description || '', lines: [m.update ? { v: 'mod.update', title: `Update to ${m.update}`, icon: PI.again } : null, m.update ? { v: 'modNews', title: `What is new in ${m.update}`, icon: I.log } : null,
      { v: 'openMod', title: 'Its page', icon: I.eye }, { v: 'mod.remove', title: 'Remove from this profile…', icon: I.trash, red: true }].filter(Boolean) });
    if (v === 'openMod') phOpen({ page: 'mod', modId: m.id, modTab: 'overview', modFrom: 'mods' }); else if (v) ACTS[v](el);
  },
  openMod(el) { phOpen({ page: 'mod', modId: el.dataset.id, modTab: 'overview', modFrom: 'mods' }); },
  openCat(el) { phOpen({ page: 'mod', modId: el.dataset.id, modTab: 'overview', modFrom: 'browse' }); },
  async achFrom() {
    const v = await phSheet({ title: 'Which achievements?', lines: [{ v: '', title: 'The game and its mods', on: !S.achSource }, ...S.ach.sources.map(s => ({ v: s.id, title: s.name, sub: `${s.done} of ${s.total}`, on: s.id === S.achSource }))] });
    if (v !== null) { S.achSource = v || null; render(); }
  },
  async catKind() {
    const v = await phSheet({ title: 'Kind of mod', lines: [{ v: '', title: 'All', on: !S.catTag }, ...catKinds(S.catalog).map(t => ({ v: t, title: t, on: t === S.catTag }))] });
    if (v !== null) { S.catTag = v; render(); }
  },
  async catOrder() {
    const v = await phSheet({ title: 'Order', lines: catSorts(S.catalog).map(([k, t]) => ({ v: k, title: t, on: k === catOrder(S.catalog) })) });
    if (v !== null) { S.catSort = v; render(); }
  },
  async copyBack(el) {
    const p = profileById(S.profile), c = p.copies.find(x => x.name === el.dataset.c);
    if (await ask({ title: `Bring back the copy of ${when(c.at)}?`, text: 'It takes the place of the current game files.', buttons: ['Cancel', 'Bring it back'], main: 1 }) === 1) {
      S.keepScroll = true; setState(await run('backup.restore', { profile: p.id, copy: c.name }, 'Copy brought back'));
    }
  },
  async copiesKept() { phSetLauncher('copiesKept', 'Backups kept for each profile', S.data.launcher.copiesChoices.map(n => [n, String(n)])); },
  async style() { phSetLauncher('style', 'Style', LOOKS); },
  async letters() { phSetLauncher('letters', 'Letters', LETTERS); },
  async startPage() { phSetLauncher('startPage', 'The launcher opens on', PH_START); },
};
async function phSetLauncher(key, title, choices) {
  const now = S.data.launcher[key], known = choices.some(c => c[0] === now);
  const v = await phSheet({ title, lines: choices.map(([k, t], i) => ({ v: k, title: t, on: known ? k === now : i === 0 })) });
  if (v === null) return;
  S.keepScroll = true; setState(await run('launcher.set', { key, value: v }));
}

// The keyboard comes up: a window gets smaller, and what is being written stays in sight.
const phWriting = () => { const i = document.activeElement; if (i && i.matches('.dlg input, .dlg textarea')) i.scrollIntoView({ block: 'center', behavior: 'instant' }); };
addEventListener('resize', () => { phWriting(); setTimeout(phWriting, 120); });
document.addEventListener('focusin', () => { if (document.documentElement.classList.contains('typing')) phWriting(); });
