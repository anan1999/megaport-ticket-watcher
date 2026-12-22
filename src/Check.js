(() => {
  const page = document.title + ' ' + (document.body?.innerText || '').slice(0, 2500);
  if (/paused access|high activity on your network|too many requests|access denied|網路活動量過高|暫停存取|請求過於頻繁/i.test(page))
    return 'limited';
  if (/verify (you are|you're) (a )?human|please complete the security check|請完成人機驗證|驗證您是人類|您正在排隊|you are now in the queue/i.test(page))
    return 'challenge';
  if (!document.body?.innerText.trim()) return 'blank';
  if (location.origin + location.pathname !== 'https://tixcraft.com/ticket/area/27_megaport/24353'
      || !document.title.includes('2027大港開唱')
      || !document.querySelector('#gameId option:checked')?.textContent.includes('一般預售票專區'))
    return 'unknown';
  const area = document.querySelector('#selectseat');
  if (!area || !area.getClientRects().length) return 'unknown';
  const names = ['雙日聯票', '船鳴套票', '3/20單日票', '3/21單日票'];
  const result = [];
  for (const name of names) {
    const prefix = '全區(' + name + ')';
    const compact = s => s.normalize('NFKC').replace(/\s+/g, '');
    const rows = Array.from(area.querySelectorAll('li')).filter(el =>
      el.getClientRects().length && compact(el.innerText).startsWith(prefix));
    if (rows.length !== 1) { result.push('?'); continue; }
    const row = rows[0];
    const status = compact(row.innerText).slice(prefix.length);
    if (/^(已售完|已售罄|售完|售罄|soldout)$/i.test(status)) { result.push('0'); continue; }
    const link = row.querySelector('a,button');
    if (!link || !link.getClientRects().length ||
        link.closest('[disabled],[aria-disabled="true"],.disabled') ||
        getComputedStyle(link).pointerEvents === 'none' ||
        getComputedStyle(link).visibility !== 'visible') { result.push('?'); continue; }
    const count = status.match(/^(?:剩餘|剩下|剩|尚餘|餘票|剩餘票數|剩餘張數):?([1-9]\d{0,5})張?$/);
    result.push(count ? count[1] : /^(熱賣中|現正熱賣|尚有票|有票|可購買|立即購票|販售中|銷售中|available|onsale)$/i.test(status) ? '+' : '?');
  }
  return result.join(',');
})()
