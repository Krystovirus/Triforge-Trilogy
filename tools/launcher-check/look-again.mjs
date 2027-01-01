// A new version of Triforge at its first start: the question on the look once more, the look in use in focus; answered, it rests until the next version.
export default async ({ ev, key, shot, wait, say }) => {
  for (let i = 0; i < 20 && !await ev(`!!document.querySelector('.lookc')`); i++) await wait(150);
  const on = () => ev(`[...document.querySelectorAll('.lookc')].findIndex(c => c === document.activeElement)`);
  say('answered in the version before: asked again', await ev(`document.querySelectorAll('.lookc').length`) === 4);
  say('the look in use (Dark World) is kept and in focus', await on() === 1 && await ev('S.data.launcher.style') === 'dark', String(await on()));
  await shot('1_question');
  await key('Enter'); await wait(900);
  say('answered: the same look, not asked any more', await ev(`!document.querySelector('.lookc') && S.data.launcher.style + ' ' + S.data.launcher.asksLook`) === 'dark false');
  await shot('2_home');
};
