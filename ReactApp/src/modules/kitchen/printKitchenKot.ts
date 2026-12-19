import type { KitchenKot } from './kitchenService';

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

/** Opens a thermal-style KOT window and triggers print. */
export function printKitchenKot(kot: KitchenKot): void {
  const when = new Date(kot.createdAt);
  const whenLabel = Number.isNaN(when.getTime())
    ? ''
    : when.toLocaleString(undefined, {
        day: '2-digit',
        month: 'short',
        hour: '2-digit',
        minute: '2-digit',
      });

  const meta: string[] = [];
  if (kot.tableName) meta.push(`Table: ${escapeHtml(kot.tableName)}`);
  if (kot.invoiceNo) meta.push(`Invoice: ${escapeHtml(kot.invoiceNo)}`);

  const sectionsHtml = (kot.sections ?? [])
    .map((section) => {
      const lines = (section.lines ?? [])
        .map(
          (line) => `
          <tr>
            <td class="qty">${escapeHtml(formatQty(line.qty))}</td>
            <td>
              <div class="name">${escapeHtml(line.productName)}</div>
              ${line.notes ? `<div class="note">${escapeHtml(line.notes)}</div>` : ''}
            </td>
          </tr>`
        )
        .join('');
      return `
        <h2>${escapeHtml(section.sectionName || 'General')}</h2>
        <table>${lines}</table>`;
    })
    .join('');

  const html = `<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8" />
  <title>KOT ${escapeHtml(kot.ticketNo)}</title>
  <style>
    @page { size: 80mm auto; margin: 4mm; }
    body { font-family: "Courier New", Courier, monospace; font-size: 13px; color: #111; margin: 0; }
    h1 { font-size: 16px; margin: 0 0 4px; text-align: center; }
    h2 { font-size: 13px; margin: 10px 0 4px; border-bottom: 1px dashed #333; padding-bottom: 2px; }
    .meta { text-align: center; font-size: 12px; margin-bottom: 8px; }
    table { width: 100%; border-collapse: collapse; }
    td { vertical-align: top; padding: 3px 0; }
    td.qty { width: 28px; font-weight: bold; }
    .name { font-weight: bold; }
    .note { font-size: 11px; color: #333; }
    .footer { margin-top: 12px; text-align: center; font-size: 11px; }
  </style>
</head>
<body>
  <h1>KITCHEN ORDER</h1>
  <div class="meta">
    <div><strong>${escapeHtml(kot.ticketNo)}</strong></div>
    ${whenLabel ? `<div>${escapeHtml(whenLabel)}</div>` : ''}
    ${meta.map((m) => `<div>${m}</div>`).join('')}
  </div>
  ${sectionsHtml || '<p>No items</p>'}
  <div class="footer">— KOT —</div>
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
