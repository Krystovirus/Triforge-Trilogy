// A profile's patches: added from the menu or dropped, several together, their order, turned on and off, two that cannot be together, removed.
export default async ({ ev, key, click, shot, wait, say }) => {
  const until = async (what, s = 60) => { for (let i = 0; i < s * 5 && !(await ev(what)); i++) await wait(200); return ev(what); };
  const name = () => ev(`(S.data.roms.find(r=>r.sha1===(profileById(S.profile).rom||{}).sha1)||{}).name||''`);
  // an .ips made here: a few colors (0x0DD308, Link's green clothes), and with `more` some of the program
  const drop = (file, records) => ev(`(async()=>{const r=${JSON.stringify(records)}, b=[80,65,84,67,72];
    for(const [at,n,v] of r){b.push(at>>16,at>>8&255,at&255,n>>8,n&255);for(let i=0;i<n;i++)b.push(v)} b.push(69,79,70);
    const d=new DataTransfer();d.items.add(new File([new Uint8Array(b)],${JSON.stringify(file)}));
    document.dispatchEvent(new DragEvent('drop',{dataTransfer:d,bubbles:true,cancelable:true}));})()`);
  await click('.nav [data-go=profiles]'); await wait(150); await click('[data-go=profile]'); await wait(300);
  const played = await ev(`(profileById(S.profile).rom||{}).sha1||''`), choose = async sha => { await click('[data-act=dataMenu]'); await wait(200); const one = '[data-act=dataChoose][data-r="' + sha + '"]'; await ev(`document.querySelector(${JSON.stringify(one)}).scrollIntoView({block:'nearest'})`); await wait(100); await click(one); await wait(400); };
  if (await ev(`(S.data.roms.find(r=>r.sha1==='${played}')||{}).edited`)) {
    await click('[data-act=dataMenu]'); await wait(200); say('a game changed with the editor takes no patch', !(await ev(`!!document.querySelector('[data-act=dataPatch]')`))); await click('[data-act=dataMenu]'); await wait(200);
  }
  await choose('6D4F10A8B10E10DBE624CB23CF03B88BB8252973');
  const before = await name(), games = await ev(`S.data.roms.length`);
  const list = () => ev(`profileById(S.profile).patches.map(i=>(i.on?'':'off ')+i.name).join(', ')`);
  const text = () => ev(`(document.querySelector('.dlg')||{innerText:''}).innerText.replace(/\\n+/g,' / ')`);
  const id = n => ev(`profileById(S.profile).patches.find(i=>i.name===${JSON.stringify(n)}).id`);
  const act = async (what, n) => { await click(`[data-act="patch.${what}"][data-k="${await id(n)}"]`); await until(`!S.patching`, 20); await wait(250); };
  const ready = async () => { await until(`!!document.querySelector('.dlg .onb-ok')`); await wait(250); };
  say('the profile plays the USA version', await ev(`(profileById(S.profile).rom||{}).label`) === 'USA', before);
  for (const i of await ev(`profileById(S.profile).patches.map(i=>i.name)`)) { await click('[data-act=ptab][data-t=patches]'); await wait(200); await click(`[data-act="patch.remove"][data-k="${await id(i)}"]`); await wait(300); await key('Enter'); await wait(500); }
  await click('[data-act=dataMenu]'); await wait(200); await shot('1_menu');
  await click('.pf-menu [data-t=patches]'); await wait(300); await shot('2_vide');
  say('the Patches tab, from the menu of the game', await ev(`S.ptab`) === 'patches' && await ev(`!!document.querySelector('.estate [data-act=dataPatch]')`));

  await click('[data-act=dataPatch]'); await wait(300); await shot('3_carte');
  await drop('readme.txt', [[0x0dd308, 30, 40]]); await wait(300);
  say('a file that is no patch', (await ev(`document.querySelector('.romerr')?.textContent`)).includes('not a patch'), await ev(`document.querySelector('.romerr')?.textContent`));
  await drop('Program only.ips', [[0x0039, 2, 0xea]]); await until(`S.onb && S.onb.phase==='pick' && S.onb.error`); await shot('4_programme');
  say('a patch of the program alone is refused, and why', (await ev(`S.onb.error`)).includes('program'), await ev(`S.onb.error`));
  await drop('Blue_clothes.ips', [[0x0dd308, 30, 0x40]]); await ready(); await shot('5_mis');
  const told = await text();
  say('what it changes, told', told.includes('The colors') && !told.includes('how the game works'), told);
  await key('Enter'); await wait(300);
  say('in the list, on', await list() === 'Blue clothes', await list());
  say('no game added to the player\'s own', await ev(`S.data.roms.length`) === games);

  await drop('More.ips', [[0x0dd326, 30, 0x20], [0x0039, 2, 0xea]]); await ready(); await shot('6_deux');
  say('a second one dropped on the page, with a little of the program', (await text()).includes('how the game works a little')); await key('Enter'); await wait(300);
  await drop('Red_clothes.ips', [[0x0dd308, 30, 0x11]]); await ready(); await key('Enter'); await wait(300); await shot('7_trois');
  const covered = () => ev(`[...document.querySelectorAll('.pf-mrow')].filter(r=>r.querySelector('.pn')).map(r=>r.querySelector('.nm').textContent+': '+r.querySelector('.pn').textContent).join(' | ')`);
  say('three on, what is under another is told', await list() === 'Red clothes, More, Blue clothes' && (await covered()).includes('Blue clothes: Not played, “Red clothes”'), await covered());
  await act('down', 'Red clothes'); await act('down', 'Red clothes'); await shot('8_ordre');
  say('moved under it: told the other way', await list() === 'More, Blue clothes, Red clothes' && (await covered()).includes('Red clothes: Not played, “Blue clothes”'), await covered());
  say('the button pressed keeps the focus', await ev(`document.activeElement?.dataset?.act||''`) === 'patch.up', await ev(`document.activeElement?.dataset?.act||''`));
  await act('toggle', 'Blue clothes'); await shot('9_eteint');
  say('one turned off', await list() === 'More, off Blue clothes, Red clothes' && !(await covered()), await list());
  await act('toggle', 'Blue clothes'); say('on again', await list() === 'More, Blue clothes, Red clothes', await list());

  // two that change where the same door of the world leads
  await drop('One_world.ips', [[0x0dbb73, 2, 0x10]]); await ready(); await key('Enter'); await wait(300);
  await drop('Another_world.ips', [[0x0dbb73, 2, 0x20]]); await until(`!!document.querySelector('.dlg [data-b="1"]') && !S.onb`); await wait(300); await shot('10_conflit');
  say('two that change the same places: which one is asked', (await text()).includes('same places') && (await list()).startsWith('off Another world, One world'), await text());
  await key('Enter'); await until(`!document.querySelector('.dlg') && !S.patching`, 20); await wait(300); await shot('11_choisi');
  say('the other one off in its place', (await list()).startsWith('Another world, off One world'), await list());

  await click(`[data-act="patch.name"][data-k="${await id('Red clothes')}"]`); await wait(200);
  await ev(`document.getElementById('askv').value='My red'`); await click('.dlg [data-b="1"]'); await wait(400);
  say('renamed', (await list()).includes('My red'), await list());
  for (const n of ['More', 'Blue clothes', 'My red', 'Another world', 'One world']) { await click(`[data-act="patch.remove"][data-k="${await id(n)}"]`); await wait(250); await key('Enter'); await until(`!document.querySelector('.dlg') && !S.patching`, 20); await wait(250); }
  await shot('12_plus_rien');
  say('all removed: the game as it was', !(await list()) && await name() === before && await ev(`S.data.roms.length`) === games, await name());
  if (played) await choose(played);
};
