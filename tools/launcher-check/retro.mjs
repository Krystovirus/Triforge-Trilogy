// RetroAchievements in the launcher: chosen for a profile, the account, the list, what is said when something is missing. The site is ours.
import { writeFileSync } from 'node:fs';
export default async ({ ev, key, click, shot, wait, say }) => {
  const until = async (what, s = 15) => { for (let i = 0; i < s * 10 && (await ev(what)) !== true; i++) await wait(100); return await ev(what) === true; };
  const site = q => fetch(`http://127.0.0.1:8790/control?${q}`);
  const text = sel => ev(`(document.querySelector(${JSON.stringify(sel)})||{innerText:''}).innerText.replace(/\\s*\\n+\\s*/g,' / ')`);
  const P = 'profileById(S.profile)', rom = label => ev(`S.data.roms.find(r=>r.label.startsWith('${label}')&&!r.patch&&!r.edited)?.sha1||''`);
  const use = async sha => { await ev(`(async()=>{setState(await Bridge.call('rom.use',{profile:S.profile,sha1:'${sha}'}));S.achFor=null;render()})()`); await wait(300); };
  const fill = (id, v) => ev(`document.getElementById('${id}').value=${JSON.stringify(v)}`);
  await click('.nav [data-go=profiles]'); await wait(150); await click('[data-go=profile]'); await wait(300);
  const on = await ev(`JSON.stringify(${P}.mods.filter(m=>!m.off).map(m=>m.folder))`);   // (on again at the end: the self test needs one)
  await ev(`(async()=>{setState(await Bridge.call('retro.choose',{profile:S.profile,which:'triforge'}));for(const m of ${P}.mods.filter(m=>!m.off))setState(await Bridge.call('mod.toggle',{profile:S.profile,mod:m.folder}))})()`);
  const before = await ev(`(${P}.rom||{}).sha1||''`), usa = await rom('USA'), other = await rom('Fran') || await rom('Germ') || await rom('Euro') || await rom('Jap');
  await use(usa); await shot('1_overview');
  say('the overview says it can be chosen', await ev(`!!document.querySelector('.rhint')`));
  await click('.rhint'); await until(`!!document.querySelector('.achpick')`); await wait(300); await shot('2_triforge');
  say('two choices, Triforge\'s first', await ev(`[...document.querySelectorAll('.achc')].map(b=>b.getAttribute('aria-checked')).join()`) === 'true,false');

  await click('.achc[data-which=retro]'); await until(`!!document.getElementById('rpass')`); await wait(300); await shot('3_login');
  say('chosen: the account is asked for', await ev(`!!document.getElementById('rpass')&&!!${P}.retro`));
  await key('Escape'); await wait(300); await shot('4_no_account');
  say('no account: said, with the way to have one', (await text('.estate')).includes('Log in') && await ev(`!!document.querySelector('.estate [data-act=url]')`), await text('.estate'));
  await click('.estate [data-act=retroLogin]'); await wait(300); await fill('ruser', 'Tester'); await fill('rpass', 'wrong'); await click('.dlg [data-b="1"]');
  await until(`!!document.querySelector('.dlg .notice.warn')`); await wait(200); await shot('5_refused');
  say('a wrong password: why, and the name stays', (await text('.dlg .notice')).includes('do not go together') && await ev(`document.getElementById('ruser').value`) === 'Tester', await text('.dlg .notice'));
  say('the password is not kept in the page', await ev(`document.getElementById('rpass').value`) === '');
  await fill('rpass', 'a password'); await ev(`document.getElementById('rpass').focus()`); await key('Enter');
  await until(`document.querySelectorAll('.arow.ra').length===8`); await until(`[...document.querySelectorAll('.arow.ra img')].every(i=>i.src.startsWith('data:image/png'))`); await wait(300); await shot('6_list');
  say('the list, one earned, its points', (await text('.abig')).includes('1 of 8') && (await text('.abig')).includes('25 of 113 points'), await text('.abig'));
  say('each with its picture', await ev(`[...document.querySelectorAll('.arow.ra img')].every(i=>i.src.startsWith('data:image/png'))`));
  say('the account, its points', (await text('.raccount')).includes('Tester') && (await text('.raccount')).includes('1,274'), await text('.raccount'));
  await click('[data-act=achShow][data-f=done]'); await wait(200); say('the ones earned alone', await ev(`document.querySelectorAll('.arow.ra').length`) === 1);
  await click('[data-act=achShow][data-f=all]'); await wait(200);
  await click('.ptabbar [data-t=overview]'); await wait(300); await shot('7_overview');
  say('the overview and the top of the page say it', (await text('.stats')).includes('RetroAchievements 1 / 8') && (await text('.pf-ach')).includes('Long ago'), await text('.stats'));

  // what the game earned since (its own note): shown without the site
  const folder = process.cwd() + '/local/tf_launcher_test/LauncherData/retro';
  await site('down=1');
  writeFileSync(`${folder}/games/608c22b8ff930c62dc2de54bcd6eba72-tester-earned.json`, JSON.stringify({ 101: '2026-12-31T20:00:00', 105: '2026-09-21T10:00:00' }));
  await ev(`(async()=>{setState(await Bridge.call('state'))})()`); await wait(200);
  say('what the game just earned, without the site', (await text('.stats')).includes('2 / 8'), await text('.stats'));
  await ev(`S.achFor=null`); await click('.ptabbar [data-t=achievements]'); await wait(300);
  await ev(`loadRetro(S.profile,true)`); await until(`!!S.retroError`); await wait(200); await shot('8_no_line');
  say('no Internet: said, the list stays', (await text('.popts > .notice')).includes('cannot be reached') && await ev(`document.querySelectorAll('.arow.ra').length`) === 8, await text('.popts > .notice'));
  await site('down=0');

  // mods on: nothing is counted, unless the player says so
  const mod = await ev(`(${P}.mods[0]||{}).folder||''`);
  if (mod) {
    await ev(`(async()=>{setState(await Bridge.call('mod.toggle',{profile:S.profile,mod:${JSON.stringify(mod)}}))})()`); await wait(300); await shot('9_mods');
    say('mods on: said', (await text('.rmods')).includes('nothing is counted'), await text('.rmods'));
    await click('[data-act=retroMods][data-v="1"]'); await wait(300); say('counted with them, the player\'s choice', (await text('.rmods')).includes('They count') && await ev(`${P}.retro.withMods`));
    await click('[data-act=retroMods][data-v=""]'); await wait(300);
    await ev(`(async()=>{setState(await Bridge.call('mod.toggle',{profile:S.profile,mod:${JSON.stringify(mod)}}))})()`); await wait(200);
  } else say('a mod in the profile, for the trial', false);

  if (other) {
    await use(other); await until(`${P}.retro.state==='none'`); await wait(300); await shot('10_other_version');
    say('another version: none, and the American one offered', (await text('.estate')).includes('American'), await text('.estate'));
    await click('[data-act=retroUsa]'); await until(`${P}.retro?.state==='ok'`); await wait(300);
    say('the American version, in one press', await ev(`${P}.rom.sha1`) === usa);
  } else say('another version of the game, for the trial', false);

  await site('token=ANOTHER'); await ev(`loadRetro(S.profile,true)`); await until(`${P}.retro.state==='login'`); await wait(300); await shot('11_again');
  say('the site knows this computer no more: log in again', (await text('.estate')).includes('Log in again'), await text('.estate'));
  await click('.estate [data-act=retroLogin]'); await wait(300); say('with the same name', await ev(`document.getElementById('ruser').value`) === 'Tester' && await ev(`document.activeElement.id`) === 'rpass');
  await fill('rpass', 'a password'); await click('.dlg [data-b="1"]'); await until(`${P}.retro.state==='ok'`); await wait(300);
  await click('.nav [data-go=settings]'); await wait(300); await ev(`document.querySelector('.lsets .raccount').scrollIntoView({block:'center'})`); await wait(150); await shot('12_settings');
  say('the account in Settings', (await text('.lsets .raccount')).includes('Tester'));
  await click('.lsets [data-act=retroLogout]'); await wait(250); await click('.dlg [data-b="1"]'); await until(`!S.data.launcher.retro`); await wait(200);
  say('logged out', await ev(`!S.data.launcher.retro&&!S.data.launcher.retroAgain`));

  await click('.nav [data-go=profiles]'); await wait(150); await click('[data-go=profile]'); await wait(200); await click('.ptabbar [data-t=achievements]'); await wait(300);
  await click('.achc[data-which=triforge]'); await wait(500); await shot('13_back');
  say('Triforge\'s again', await ev(`!${P}.retro&&document.querySelectorAll('.achc.on').length===1&&document.querySelector('.achc.on').dataset.which==='triforge'`));
  await key('Tab'); say('the keyboard and the controller reach the choice', await ev(`[...document.querySelectorAll('.achc')].every(b=>b.tabIndex>=0)`));
  if (before && before !== usa) await use(before);
  await ev(`(async()=>{for(const f of ${on})if(${P}.mods.find(m=>m.folder===f)?.off)setState(await Bridge.call('mod.toggle',{profile:S.profile,mod:f}))})()`);
};
