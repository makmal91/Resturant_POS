import type { KitchenKot, KitchenKotSection } from './kitchenService';
import { getKotPrintConfig } from './kotPrintConfig';

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function formatQty(qty: number): string {
  return Number.isInteger(qty) ? String(qty) : qty.toFixed(2);
}

/** Opens a thermal-style KOT window (80mm, same look as the sales receipt) and triggers print. */
export function printKitchenKot(kot: KitchenKot): void {
  const when = new Date(kot.createdAt);
  const valid = !Number.isNaN(when.getTime());
  const dateLabel = valid
    ? when.toLocaleString(undefined, {
        year: 'numeric',
        month: 'short',
        day: '2-digit',
        hour: '2-digit',
        minute: '2-digit',
      })
    : '';

  const allSections = kot.sections ?? [];
  const orderLabel = kot.tableName ? 'Dine-in' : 'Takeaway / Delivery';
  const metaRow = (label: string, value: string) =>
    `<div class="meta-row"><span class="label">${label}</span><span class="value">${escapeHtml(value)}</span></div>`;

  const buildSlip = (sections: KitchenKotSection[], subtitle: string, last: boolean) => {
    const lineCount = sections.reduce((n, s) => n + (s.lines ?? []).length, 0);
    const totalQty = sections.reduce(
      (n, s) => n + (s.lines ?? []).reduce((q, l) => q + (Number(l.qty) || 0), 0),
      0
    );
    const sectionsHtml = sections
      .map((section) => {
        const rows = (section.lines ?? [])
          .map(
            (line) => `
          <div class="row">
            <div class="col-item">
              <p class="name">${escapeHtml(line.productName)}</p>
              ${line.notes ? `<p class="sub">Note: ${escapeHtml(line.notes)}</p>` : ''}
            </div>
            <span class="col-qty qty">${escapeHtml(formatQty(line.qty))}</span>
          </div>`
          )
          .join('');
        return `
        <div class="section-name">${escapeHtml(section.sectionName || 'General')}</div>
        ${rows}`;
      })
      .join('');
    return `
  <section class="slip${last ? '' : ' slip-break'}">
  <header class="header">
    <h1 class="title">Kitchen Order</h1>
    <p class="subtitle">${escapeHtml(kot.ticketNo)}${subtitle ? ` · ${escapeHtml(subtitle)}` : ''}</p>
  </header>
  <hr class="divider" />
  ${metaRow('Date', dateLabel)}
  ${metaRow('Type', orderLabel)}
  ${kot.tableName ? `<div class="meta-row table-row"><span class="label">Table</span><span class="value">${escapeHtml(kot.tableName)}</span></div>` : ''}
  ${kot.waiterName ? metaRow('Waiter', kot.waiterName) : ''}
  ${kot.invoiceNo ? metaRow('Invoice', kot.invoiceNo) : ''}
  <hr class="divider solid" />
  <div class="head"><span>Item</span><span class="col-qty">Qty</span></div>
  ${sectionsHtml || '<p>No items</p>'}
  <hr class="divider solid" />
  <div class="count"><span>${lineCount} ${lineCount === 1 ? 'item' : 'items'}</span><span>Total qty: ${escapeHtml(formatQty(totalQty))}</span></div>
  <hr class="divider" />
  <footer class="footer"><strong>Kitchen copy</strong>Powered by AKHSoft</footer>
  </section>`;
  };

  const split = getKotPrintConfig().splitBySection && allSections.length > 1;
  const slipsHtml = split
    ? allSections
        .map((section, i) => buildSlip([section], section.sectionName || 'General', i === allSections.length - 1))
        .join('')
    : buildSlip(allSections, '', true);

  const html = `<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8" />
  <title>KOT ${escapeHtml(kot.ticketNo)}</title>
  <style>
    @page { size: 80mm auto; margin: 4mm 3mm; }
    * { box-sizing: border-box; }
    body { font-family: 'Segoe UI', system-ui, -apple-system, sans-serif; font-size: 11px; line-height: 1.35; color: #111; margin: 0; background: #fff; }
    p { margin: 0; }
    .header { text-align: center; margin-bottom: 0.65rem; }
    .title { font-size: 1.6em; font-weight: 700; letter-spacing: 0.02em; margin: 0 0 0.2rem; }
    .subtitle { font-size: 0.98em; font-weight: 600; color: #222; }
    .divider { border: none; border-top: 1px dashed #bbb; margin: 0.55rem 0; }
    .divider.solid { border-top-style: solid; }
    .meta-row { display: flex; justify-content: space-between; gap: 0.5rem; font-size: 0.95em; margin-bottom: 0.25rem; }
    .label { color: #555; flex-shrink: 0; }
    .value { text-align: right; font-weight: 600; word-break: break-word; }
    .table-row .value { font-size: 1.25em; font-weight: 800; }
    .head, .row { display: grid; grid-template-columns: minmax(0, 1fr) 16mm; column-gap: 0.35rem; align-items: start; }
    .head { font-size: 0.82em; font-weight: 700; text-transform: uppercase; letter-spacing: 0.04em; color: #555; padding-bottom: 0.25rem; border-bottom: 1px solid #bbb; }
    .col-qty { text-align: right; }
    .section-name { margin-top: 0.5rem; padding: 0.15rem 0; font-size: 0.82em; font-weight: 700; text-transform: uppercase; letter-spacing: 0.08em; color: #555; border-bottom: 1px solid #bbb; }
    .row { padding: 0.35rem 0; border-bottom: 1px dotted #ddd; }
    .name { font-size: 1.2em; font-weight: 600; }
    .sub { margin-top: 0.1rem; font-size: 0.95em; color: #555; }
    .qty { font-size: 1.45em; font-weight: 800; font-variant-numeric: tabular-nums; line-height: 1.1; }
    .count { display: flex; justify-content: space-between; font-size: 0.92em; font-weight: 600; margin: 0.2rem 0 0.35rem; }
    .footer { text-align: center; color: #555; font-size: 0.92em; }
    .footer strong { display: block; color: #111; margin-bottom: 0.2rem; }
    .slip-break { page-break-after: always; break-after: page; }
  </style>
</head>
<body>
${slipsHtml}
  <script>
    window.onload = function () {
      setTimeout(function () { window.print(); }, 200);
    };
  </script>
</body>
</html>`;

  const popup = window.open('', '_blank', 'width=360,height=640');
  if (!popup) return;
  popup.document.open();
  popup.document.write(html);
  popup.document.close();
}
