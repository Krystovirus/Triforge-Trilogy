// How RetroAchievements look in the launcher: each look, and as on a phone. Pictures to be looked at.
import { readFileSync } from 'node:fs';
export default async ({ ev, click, shot, wait, say, send }) => {
  const site = q => fetch(`http://127.0.0.1:8790/control?${q}`);
  await click('.nav [data-go=profiles]'); await wait(150); await click('[data-go=profile]'); await wait(300);
  const st = x => ev(`(async()=>{setState(await Bridge.call(${x}))})()`);
  await st(`'retro.choose',{profile:S.profile,which:'retro'}`);
  await st(`'rom.use',{profile:S.profile,sha1:S.data.roms.find(r=>r.label==='USA').sha1}`);
  await st(`'retro.login',{user:'Tester',password:'a password'}`);
  await ev(`S.achFor=null`); await click('.ptabbar [data-t=achievements]'); await wait(1500);
  await click('.ptabbar [data-t=overview]'); await wait(300); await shot('d_overview');
  await st(`'launcher.set',{key:'style',value:'classic'}`); await wait(300); await click('.ptabbar [data-t=achievements]'); await wait(500); await shot('d_classic');
  await st(`'launcher.set',{key:'style',value:'dark'}`); await wait(300);
  await st(`'mod.toggle',{profile:S.profile,mod:profileById(S.profile).mods[0].folder}`); await wait(300); await shot('d_dark_mods');
  // as on a phone: its pages and its styles put in, as the Android application's page has them (Shell/Assets.cs)
  const ui = new URL('../../src/Triforge.Launcher/ui/', import.meta.url), css = readFileSync(new URL('phone.css', ui), 'utf8'), js = readFileSync(new URL('phone.js', ui), 'utf8');
  await send('Emulation.setDeviceMetricsOverride', { width: 400, height: 860, deviceScaleFactor: 2, mobile: false });
  await ev(`(()=>{const s=document.createElement('style');s.textContent=${JSON.stringify(css)};document.head.insertBefore(s,[...document.head.querySelectorAll('style')].pop());document.documentElement.classList.add('android');
    const c=document.createElement('script');c.textContent=${JSON.stringify(js)};document.body.appendChild(c);const f=Bridge.call;Bridge.call=async(...a)=>{const d=await f(...a);if(d?.launcher)d.launcher.system='android';return d};const g=setState;setState=d=>{if(d?.launcher)d.launcher.system='android';g(d)};S.data.launcher.system='android';render()})()`); await wait(600);
  await ev(`phOpen({page:'profile',profile:S.profile,ptab:'overview'})`); await wait(600); await shot('p_profile');
  await ev(`phOpen({ptab:'achievements'})`); await wait(900); say('letters', true, await ev(`(()=>{const h=document.querySelector('.m-top h1'),r=document.createRange();r.selectNodeContents(h);return getComputedStyle(h).fontSize+' '+h.clientWidth+' '+r.getBoundingClientRect().width})()`)); await shot('p_ach');
  await ev(`document.querySelector('.main').scrollTop=700`); await wait(300); await shot('p_ach2');
  await st(`'mod.toggle',{profile:S.profile,mod:profileById(S.profile).mods[0].folder}`);
  await st(`'retro.logout'`); await ev(`S.achFor=null;render()`); await wait(500); await shot('p_login');
  await ev(`document.querySelector('[data-act=retroLogin]').click()`); await wait(500); await shot('p_dialog'); await ev(`document.querySelector('.dlg [data-b="0"]').click()`); await wait(200);
  await st(`'retro.choose',{profile:S.profile,which:'triforge'}`); await ev(`S.achFor=null;render()`); await wait(500); await shot('p_triforge');
};
