// The save editor (Shell/Bridge: save.open, save.write) and the saves of emulators (emu.*). What can be changed, and how, comes from the program
// (Model/SaveFields, and each mod's save-editor.json): this page only draws it, keeps what was changed, and sends it all at once.

// ------------------------------------------------------------------ the editor's page
const svFields = d => d.pages.flatMap(p => p.groups).flatMap(g => g.fields);
const svNow = f => S.sv.changes[f.id] ?? f.value;
const svCount = () => Object.keys(S.sv?.changes || {}).length;

async function openSave(profile, slot) {
  const d = await run('save.open', { profile, slot });
  if (!d) return;
  S.sv = { profile, slot, data: d, page: d.pages[0].id, changes: {} };
  enter('save', profile);
}

function savePage() {
  const V = S.sv, p = V && profileById(V.profile);
  if (!p) return profiles();
  const tabs = V.data.pages, page = tabs.find(x => x.id === V.page) || tabs[0];
  const changed = x => x.groups.some(g => g.fields.some(f => f.id in V.changes));
  const head = `<h1>${T(`File ${V.slot}`)}<span class="sv-name">${esc(V.data.name)}</span></h1>`;
  const bar = tabs.map(x => `<button role="tab" aria-selected="${x === page}" data-act="svTab" data-t="${esc(x.id)}" class="${x === page ? 'on' : ''}">${x.mod ? `${I.mods}<span translate="no">${esc(x.name)}</span>` : `<span>${esc(x.name)}</span>`}${changed(x) ? '<i class="sv-dot"></i>' : ''}</button>`).join('');
  const dungeons = page.groups.filter(g => g.look === 'dungeon'), others = page.groups.filter(g => g.look !== 'dungeon');
  const body = `${page.note ? `<p class="sv-note">${esc(page.note)}</p>` : ''}
    <div class="sv-groups ${others.length < 2 ? 'one' : ''}">${svColumns(others).map(c => `<div class="col">${c.map(svGroup).join('')}</div>`).join('')}</div>
    ${dungeons.length ? `<div class="panel sv-duns">${dungeons.map(g => `<div class="sv-dun"><b>${esc(g.name)}</b>${svControl(g.fields[0], true)}<div class="sv-chips">${g.fields.slice(1).map(f => svChip(f, g.name)).join('')}</div></div>`).join('')}</div>` : ''}`;
  const foot = `<div class="sv-bar"><span class="t" id="svsays" role="status">${svSays()}</span><button class="btn" data-act="svUndo" ${svCount() ? '' : 'disabled'}>Undo</button><button class="btn gold" data-act="svSave" ${svCount() ? '' : 'disabled'}>Save</button></div>`;
  if (onPhone()) return phPage(`${T(`File ${V.slot}`)} · ${esc(V.data.name)}`, `<div class="ptabbar" role="tablist">${bar}</div><div role="tabpanel">${body}</div>${foot}`, { sub: esc(p.name), cls: 'sv' });
  return `<section class="screen sv">${backButton()}${head}
    <div class="ptabbar" role="tablist" aria-label="What is in this file">${bar}</div><div role="tabpanel">${body}</div>${foot}</section>`;
}
const svGroup = g => `<div class="panel"><h3 class="sec" aria-level="2">${esc(g.name)}</h3>${svAllChips(g) ? `<div class="sv-chips">${g.fields.map(svChip).join('')}</div>` : g.fields.map(svRow).join('')}</div>`;
const svAllChips = g => g.fields.length > 2 && g.fields.every(f => f.type === 'switch');
// the groups side by side in two columns, in their order, where the longer column is the shortest
function svColumns(groups) {
  if (groups.length < 2) return [groups];
  const tall = list => list.reduce((n, g) => n + 2 + (svAllChips(g) ? g.fields.length / 3 : g.fields.length), 0);
  let at = 1;
  for (let i = 2; i < groups.length; i++) if (Math.max(tall(groups.slice(0, i)), tall(groups.slice(i))) < Math.max(tall(groups.slice(0, at)), tall(groups.slice(at)))) at = i;
  return [groups.slice(0, at), groups.slice(at)];
}
const svSays = () => svCount() ? T(plural(svCount(), 'change')) : T('A copy of the game files is made before each save.');

const svRow = f => `<div class="lrow sv-row ${f.id in S.sv.changes ? 'changed' : ''}" data-f="${esc(f.id)}"><div><div class="lt">${esc(f.label)}</div>${f.help ? `<small>${esc(f.help)}</small>` : ''}</div>${svControl(f)}</div>`;
const svChip = (f, of) => `<button class="sv-chip ${svNow(f) === '1' ? 'on' : ''}" aria-pressed="${svNow(f) === '1'}" data-act="svSwitch" data-k="${esc(f.id)}" ${typeof of === 'string' ? `aria-label="${esc(of)}: ${esc(f.label)}"` : ''} ${f.help ? `title="${esc(f.help)}"` : ''}>${esc(f.label)}</button>`;
function svControl(f, named) {
  const k = `data-k="${esc(f.id)}"`, v = svNow(f), name = `aria-label="${esc(f.label)}"`;
  switch (f.type) {
    case 'switch': return `<div><button class="tgl ${v === '1' ? 'on' : ''}" role="switch" aria-checked="${v === '1'}" ${name} data-act="svSwitch" ${k}></button></div>`;
    case 'choice': {
      const said = (f.choices.find(c => c[0] === v) || ['', v])[1];
      return `<button class="olistb" data-act="svList" ${k} aria-haspopup="listbox" aria-expanded="false" aria-label="${esc(f.label)}: ${esc(said)}"><span>${esc(said)}</span>${I.down}</button>`;
    }
    case 'number': return `<div class="sv-num">${named ? `<span class="muted">${esc(f.label)}</span>` : ''}<button data-act="svStep" data-by="-1" ${k} aria-label="${esc(f.label)}: less" ${+v <= f.min ? 'disabled' : ''}>−</button><input type="number" ${name} data-svf="${esc(f.id)}" min="${f.min}" max="${f.max}" value="${esc(v)}"><button data-act="svStep" data-by="1" ${k} aria-label="${esc(f.label)}: more" ${+v >= f.max ? 'disabled' : ''}>+</button></div>`;
    case 'list': {
      const on = new Set(v.split('\n'));
      return `<div class="sv-chips">${f.choices.map(c => `<button class="sv-chip ${on.has(c[0]) ? 'on' : ''}" aria-pressed="${on.has(c[0])}" data-act="svPick" ${k} data-v="${esc(c[0])}">${esc(c[1])}</button>`).join('')}</div>`;
    }
  }
  return `<div class="sv-text"><input type="text" ${name} data-svf="${esc(f.id)}" maxlength="${f.max}" value="${esc(v)}" spellcheck="false" autocomplete="off"></div>`;
}

const svField = id => svFields(S.sv.data).find(f => f.id === id);
function svSet(f, v) { if (v === f.value) delete S.sv.changes[f.id]; else S.sv.changes[f.id] = v; }
// (a field being written in stays as it is, its page is not drawn again under the cursor nor under the click that follows)
function svTold() {
  document.querySelectorAll('.sv-row').forEach(r => r.classList.toggle('changed', r.dataset.f in S.sv.changes));
  const says = document.getElementById('svsays');
  if (says) says.textContent = svSays();
  document.querySelectorAll('[data-act=svUndo],[data-act=svSave]').forEach(b => { b.disabled = !svCount(); });
}
const svWhole = (f, v) => String(Math.max(f.min, Math.min(f.max, Math.trunc(+v) || 0)));
document.addEventListener('input', e => {
  const f = e.target.dataset?.svf && svField(e.target.dataset.svf);
  if (!f) return;
  svSet(f, f.type === 'number' ? e.target.value === '' ? f.value : svWhole(f, e.target.value) : e.target.value);
  svTold();
});
document.addEventListener('change', e => {
  const f = e.target.dataset?.svf && svField(e.target.dataset.svf);
  if (!f || f.type !== 'number') return;
  e.target.value = svNow(f);
  e.target.parentElement.querySelectorAll('[data-by]').forEach(b => { b.disabled = b.dataset.by === '1' ? +e.target.value >= f.max : +e.target.value <= f.min; });
});

async function svSave() {
  const V = S.sv, d = await run('save.write', { profile: V.profile, slot: V.slot, print: V.data.print, changes: V.changes });
  if (!d) return false;
  const page = V.page;
  if (S.sv === V) S.sv = { ...V, data: d.save, changes: {}, page };
  S.keepScroll = true;
  setState(d.state);
  toast(T('✓ Saved') + (d.autosave ? '. ' + T(AUTOSAVE_GONE) : ''));
  return true;
}
const AUTOSAVE_GONE = 'The game begins from the file select next time: its autosave was from before.';
// the page left with changes not saved: asked once (app.js: render)
async function svLeft() {
  const V = S.sv;
  if (!V || S.page === 'save') return;
  if (!svCount()) { S.sv = null; return; }
  if (V.asked) return;
  V.asked = true;
  const n = await ask({ title: 'Save your changes?', text: `${T(`File ${V.slot}`)}, ${V.data.name}: ${T(plural(svCount(), 'change'))}`, buttons: ['Throw them away', 'Save'], main: 1, away: 0 });
  if (n === 1) await svSave();
  if (S.sv && S.sv.profile === V.profile && S.page !== 'save') S.sv = null;
}

// ------------------------------------------------------------------ from an emulator, and to one
const EMU_FILE = /\.(srm|sram|sav|state\d*|state\.auto|\d\d\d|frz|sfz|bst|bsz|mss|zs[\dt])$/i;
// what was found in the file (`found`), each game to put in one of the profile's three files, or in none
async function takeGames(p, found) {
  if (!found) return;
  const free = [0, 1, 2].filter(i => !p.files[i]), G = found.games, to = G.map(() => 0);
  // at first: each at its own place when it is free there, else the next free one; of a save state, the game that was being played alone
  const playing = G.some(g => g.playing);
  G.forEach((g, i) => {
    if (playing && !g.playing) return;
    const at = free.includes(g.slot - 1) ? g.slot - 1 : free[0];
    if (at === undefined) return;
    to[i] = at + 1;
    free.splice(free.indexOf(at), 1);
  });
  const draw = () => G.map((g, i) => `<div class="sv-found"><div class="sv-who"><b translate="no">${esc(g.name || '?')}</b><span class="muted">${g.playing ? txt('As it was being played') : g.slot ? T(`File ${g.slot} of the emulator`) : txt('As it was last saved')}</span>${hearts(g.hearts, g.max)}
      <small class="muted">${[plural(g.rupees, 'rupee'), g.pendants ? plural(g.pendants, 'pendant') : null, g.crystals ? plural(g.crystals, 'crystal') : null].filter(Boolean).map(T).join(' · ')}</small></div>
      <div class="seg2" role="group" aria-label="${txt('Where it goes')}">${[0, 1, 2, 3].map(n => `<button class="${to[i] === n ? 'on' : ''}" aria-pressed="${to[i] === n}" data-g="${i}" data-n="${n}">${n ? T(`File ${n}`) : txt('Leave it')}</button>`).join('')}</div></div>`).join('')
    + [1, 2, 3].filter(n => to.includes(n) && p.files[n - 1]).map(n => `<p class="sv-over">${txt(T(`File ${n}`))}: ${esc(fileName(p.files[n - 1]))} ${txt('is replaced. A copy of it stays in Backups.')}</p>`).join('');
  const answer = ask({ title: T('Import from an emulator'), text: found.warning || '', wide: true, buttons: ['Cancel', 'Import'], main: 1, html: `<div class="sv-games">${draw()}</div>` });
  const bg = ask.open, ready = () => { bg.querySelector('[data-b="1"]').disabled = !to.some(n => n); };
  ready();
  bg.querySelector('.sv-games').addEventListener('click', e => {
    const b = e.target.closest('[data-g]');
    if (!b) return;
    const i = +b.dataset.g, n = +b.dataset.n;
    if (n) to.forEach((x, j) => { if (x === n) to[j] = 0; });   // (a file takes one game)
    to[i] = n;
    bg.querySelector('.sv-games').innerHTML = draw();
    bg.querySelector(`[data-g="${i}"][data-n="${n}"]`).focus();
    ready();
  });
  if (await answer !== 1) return;
  const d = await run('emu.import', { profile: p.id, token: found.token, games: to.map((slot, game) => ({ game, slot })).filter(x => x.slot) });
  if (!d) return;
  S.keepScroll = true;
  setState(d.state);
  toast(`✓ ${T('Imported')}: ${G.filter((g, i) => to[i]).map(g => g.name || '?').join(', ')}` + (d.autosave ? '. ' + T(AUTOSAVE_GONE) : ''));
}
// one dropped on the window: true when it is such a file
async function emulatorDropped(files) {
  const f = files.length === 1 && EMU_FILE.test(files[0].name) ? files[0] : null, p = f && ((S.page === 'profile' && profileById(S.profile)) || selected());
  if (!p) return false;
  if (f.size > 32 * 1024 * 1024) { toast(T(`${f.name} is too big.`), true); return true; }
  try {
    const found = await sendFile('emu.drop', f, false, { profile: p.id });
    if (S.page !== 'profile' || S.profile !== p.id) enter('profile', p.id);
    await takeGames(p, found);
  } catch (err) { await ask({ title: 'That did not work', text: err.message }); }
  return true;
}

const SV_ACTS = {
  saveEdit(el) { return openSave(S.profile, +el.dataset.s); },
  svTab(el) { S.sv.page = el.dataset.t; S.keepScroll = true; render(); document.querySelector('.sv .ptabbar .on')?.scrollIntoView({ block: 'nearest', inline: 'center' }); },
  svSwitch(el) { const f = svField(el.dataset.k); svSet(f, svNow(f) === '1' ? '0' : '1'); S.keepScroll = true; render(); },
  svStep(el) { const f = svField(el.dataset.k); svSet(f, svWhole(f, +svNow(f) + +el.dataset.by)); S.keepScroll = true; render(); },
  svList(el) {
    const f = svField(el.dataset.k);
    openList(el, { label: f.label, choices: f.choices.map(c => c[1]), current: Math.max(0, f.choices.findIndex(c => c[0] === svNow(f))), take: i => { svSet(f, f.choices[i][0]); S.keepScroll = true; render(); } });
  },
  svPick(el) {
    const f = svField(el.dataset.k), on = new Set(svNow(f).split('\n').filter(x => x)), v = el.dataset.v;
    if (!on.delete(v)) on.add(v);
    svSet(f, f.choices.map(c => c[0]).filter(c => on.has(c)).join('\n'));
    S.keepScroll = true; render();
  },
  svUndo() { S.sv.changes = {}; S.keepScroll = true; render(); },
  svSave() { return svSave(); },
  async emuImport() { const p = profileById(S.profile); if (p) await takeGames(p, await run('emu.pick', { profile: p.id })); },
  async emuExport() {
    const f = await run('emu.export', { profile: S.profile });
    if (f) await ask({ title: T(`Exported as ${f}`), text: 'Give it the same name as your ROM, and put it where your emulator keeps its saves: most keep them beside the ROM, or in a folder named saves. Close the game in the emulator first.' });
  },
};
