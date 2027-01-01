// The GD Editor opened from the Tools page, as a player does: in the launcher's look, its window up and answering, closed after.
import { execFileSync } from 'node:child_process';
const ps = c => execFileSync('powershell', ['-NoProfile', '-Command', c], { encoding: 'utf8' }).trim();
const ours = `Get-CimInstance Win32_Process -Filter "Name='TriforgeEditor.exe'" | Where-Object { $_.CommandLine -like '*tf_launcher_test*' }`;
export default async ({ ev, click, shot, wait, say }) => {
  for (const [look, moving] of [['night', true], ['dark', false], ['classic', true]]) {
    await ev(`run('launcher.set', { key: 'style', value: '${look}' }).then(d => { setState(d); })`);
    await ev(`run('launcher.set', { key: 'moving', value: ${moving} }).then(d => { if (d) setState(d); })`); await wait(500);
    await ev(`void go('tools')`); await wait(700); await shot('1_tools_' + look);
    await click('[data-act="toolOpen"]'); await wait(900);
    if (await ev(`!!document.querySelector('.dlg [data-r], .dlg .gold')`)) { await shot('2_choice_' + look); await click('.dlg [data-r], .dlg .gold'); }
    let line = '';
    for (let i = 0; i < 20 && !line; i++) { await wait(500); line = ps(`${ours} | Select-Object -First 1 -ExpandProperty CommandLine`); }
    say(`${look}: the editor is started in the launcher's look`, line.includes(`--look ${look}`), (line.match(/--look.*/) || [line])[0]);
    await wait(7000);
    const up = ps(`${ours} | ForEach-Object { $p = Get-Process -Id $_.ProcessId; "$($p.Responding) $([int]($p.WorkingSet64 / 1MB)) MB $([int]$p.CPU) s" }`);
    say(`${look}: still there and answering`, up.startsWith('True'), up);
    ps(`${ours} | ForEach-Object { Stop-Process -Id $_.ProcessId -Force }`); await wait(700);
  }
};
