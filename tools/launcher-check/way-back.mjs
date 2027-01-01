export default async ({ ev, key, mouse, at, click, shot, wait, say, send }) => {
  const page = () => ev(`S.page+(S.page==='profile'?':'+S.ptab:S.page==='mod'?':'+S.modId:'')`), y = () => ev(`Math.round(document.querySelector('.main').scrollTop)`);
  const label = () => ev(`document.querySelector('.goback')?.textContent||''`), focus = () => ev(`(()=>{const a=document.activeElement;return (a.dataset.act||a.tagName)+'|'+(a.dataset.id||'')})()`);
  // My mods, a mod low in the list
  await click('.nav [data-go=mods]'); for (let i = 0; i < 60 && !(await ev(`!!S.mods`)); i++) await wait(100); await wait(300);
  const n = await ev(`document.querySelectorAll('.mrow2').length`);
  const last = await ev(`[...document.querySelectorAll('.nmb')].pop()?.dataset.id`);
  await ev(`[...document.querySelectorAll('.nmb')].pop().scrollIntoView({block:'center',behavior:'instant'})`); await wait(200);
  const y0 = await y();
  await click(`.nmb[data-id="${last}"]`); await wait(700); await shot('1_mod');
  say('a mod opened from My mods', await page() === 'mod:' + last, n + ' mods, ' + await page() + ', scrolled ' + y0); say('its button', await label() === 'Back to My mods', await label());
  await click('.goback button'); await wait(400);
  say('the button goes back to the list, where it was', await page() === 'mods' && Math.abs(await y() - y0) < 3, await page() + ' ' + await y());
  say('with the mod in focus', await focus() === 'openMod|' + last, await focus());
  await key('Enter'); await wait(500); say('Enter opens it', await page() === 'mod:' + last); await key('Escape'); await wait(300);
  say('Escape goes back', await page() === 'mods' && Math.abs(await y() - y0) < 3, await page() + ' ' + await y());
  // Browse, with a search
  await click('.nav [data-go=browse]'); for (let i = 0; i < 100 && !(await ev(`!!S.catalog && !S.catBusy`)); i++) await wait(100); await wait(500);
  const cards = await ev(`document.querySelectorAll('.bcard').length`);
  await ev(`[...document.querySelectorAll('.bcard')].pop().scrollIntoView({block:'center',behavior:'instant'})`); await wait(300);
  const y1 = await y(), id = await ev(`[...document.querySelectorAll('.bcard')].pop().dataset.id`);
  await click(`.bcard[data-id="${id}"]`); await wait(900); await shot('2_cat');
  say('a mod opened from Browse', await page() === 'mod:' + id, cards + ' cards, ' + await page() + ', scrolled ' + y1); say('its button', await label() === 'Back to Browse', await label());
  await ev(`document.querySelector('.main').scrollTo({top:300,behavior:'instant'})`); await wait(150); await shot('3_descendu');
  const b = await at('.goback button'); say('still in sight when the page is scrolled', b && b.t >= 54 && b.b < 145, JSON.stringify(b));
  await mouse('mouseMoved', 600, 500); await mouse('mousePressed', 600, 500, 'back', 8); await mouse('mouseReleased', 600, 500, 'back', 0); await wait(500);
  say("the mouse's back button", await page() === 'browse' && Math.abs(await y() - y1) < 3, await page() + ' ' + await y());
  say('no history of the browser', await ev('history.length') <= 2, await ev('history.length'));
  await click(`.bcard[data-id="${id}"]`); await wait(300); await click('.nav [data-go=mods]'); await wait(200); say('the menu: no way back', await label() === '', await label());
  // a profile's mods, then Browse from it, a mod, and back twice
  await click('.nav [data-go=profiles]'); await wait(150); await click('[data-go=profile]'); await wait(200); await click('.ptabbar [data-t=mods]'); await wait(200);
  const own = await ev(`document.querySelector('.pf-mrow [data-act=openMod]')?.dataset.id`);
  await click('.pf-mrow [data-act=openMod]'); await wait(600); const name = await ev(`profileById(S.profile).name`);
  say("a profile's mod", await page() === 'mod:' + own && await label() === 'Back to ' + name, await label()); await shot('4_profil');
  await key('ArrowLeft', 1); await wait(300); say("back to the profile's mods (Alt+Left)", await page() === 'profile:mods', await page());
  await click('.pf-mtools [data-go=browse]'); await wait(600); await shot('5_browse_profil'); say('Browse from a profile', await page() === 'browse', await page() + ' ' + await label());
  await click('.bcard'); await wait(600); say('then a mod', (await page()).startsWith('mod:') && await label() === 'Back to Browse', await label());
  await key('Escape'); await wait(300); const one = await page(); await key('Escape'); await wait(300); const two = await page(); say('back twice', one === 'browse' && two === 'profile:mods', one + ' then ' + two);
  await key('Escape'); await wait(200); say('then the profiles', await page() === 'profiles', await page()); await key('Escape'); await wait(200); say('and no further', await page() === 'profiles', await page());
  // a search field: Escape leaves the field, the page stays
  await click('.nav [data-go=browse]'); await wait(400); await click('.bcard'); await wait(400); await key('Escape'); await wait(300);
  await click('#catsearch, .browse input[type=text], .htools input'); await key('o'); await wait(300); const q = await ev(`document.activeElement.tagName+':'+document.activeElement.value`); await key('Escape'); await wait(150);
  say('in the search field Escape leaves the field', await page() === 'browse', q + ' -> ' + await ev(`document.activeElement.tagName`));
};
