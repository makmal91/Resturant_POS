import React from 'react';
import type { AiFunctionInfo } from './aiService';

interface Props {
  functions: AiFunctionInfo[];
  /** False when typed questions are off (disabled or limit reached): only cards that need no AI are shown. */
  canType: boolean;
  wide: boolean;
  busy: boolean;
  onAsk: (question: string) => void;
  onRun: (info: AiFunctionInfo) => void;
}

interface Card {
  name: string;
  text: string;
  /** The quick button behind it gives the same answer without any typed question. */
  plain?: boolean;
}

const sections: { title: string; tone: string; icon: string; cards: Card[] }[] = [
  {
    title: 'Sales',
    tone: 'bg-blue-50 text-blue-600',
    icon: 'M3 17l6-6 4 4 8-8M15 7h6v6',
    cards: [
      { name: 'GetSales', text: 'Aaj ki sale kitni hai?', plain: true },
      { name: 'GetProductSales', text: 'Sab se zyada bikne wale items dikhao', plain: true },
    ],
  },
  {
    title: 'Profit',
    tone: 'bg-green-50 text-green-700',
    icon: 'M12 3v18M17 7H9.5a3 3 0 000 6h5a3 3 0 010 6H6',
    cards: [
      { name: 'GetProfitLoss', text: 'Is mahine ka profit kitna hai?' },
      { name: 'GetExpenses', text: 'Is mahine paisa kahan kharch hua?' },
    ],
  },
  {
    title: 'Stock',
    tone: 'bg-amber-50 text-amber-700',
    icon: 'M21 8l-9-5-9 5v8l9 5 9-5V8zM3 8l9 5 9-5M12 13v8',
    cards: [
      { name: 'GetLowStock', text: 'Kaunsi cheezein kam reh gayi hain?', plain: true },
      { name: 'GetCustomerCredit', text: 'Kis customer par sab se zyada udhaar hai?', plain: true },
    ],
  },
  {
    title: 'Advice',
    tone: 'bg-violet-50 text-violet-700',
    icon: 'M9 18h6M10 21h4M12 3a6 6 0 00-4 10.5c.8.8 1 1.5 1 2.5h6c0-1 .2-1.7 1-2.5A6 6 0 0012 3z',
    cards: [
      { name: 'GetBusinessHealth', text: 'Mere karobar ka jaiza do', plain: true },
      { name: 'GetSalesForecast', text: 'Is mahine ki sale ka andaza batao', plain: true },
    ],
  },
];

const greeting = () => {
  const hour = new Date().getHours();
  return hour < 12 ? 'Good morning' : hour < 17 ? 'Good afternoon' : 'Good evening';
};

/** The first screen of a chat: a greeting and questions to start with, limited to what this user may see. */
const AiWelcome: React.FC<Props> = ({ functions, canType, wide, busy, onAsk, onRun }) => {
  const shown = sections
    .map((section) => ({
      ...section,
      cards: section.cards.flatMap((card) => {
        const info = functions.find((item) => item.name === card.name);
        return info && (canType || card.plain) ? [{ ...card, info }] : [];
      }),
    }))
    .filter((section) => section.cards.length > 0);

  return (
    <div className="space-y-4 py-2">
      <div className="text-center">
        <h3 className={`font-semibold text-gray-900 ${wide ? 'text-xl sm:text-2xl' : 'text-lg'}`}>
          {greeting()}! How can I help your business today?
        </h3>
        <p className="mt-1 text-gray-500">Ask about sales, stock, profit and expenses, in English or Roman Urdu.</p>
      </div>
      <div className={`grid gap-3 ${wide ? 'sm:grid-cols-2' : ''}`}>
        {shown.map((section) => (
          <div key={section.title} className="rounded-2xl border border-gray-200 bg-white p-3">
            <p className="flex items-center gap-2 font-semibold text-gray-800">
              <span className={`flex h-8 w-8 items-center justify-center rounded-lg ${section.tone}`}>
                <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2} aria-hidden="true">
                  <path strokeLinecap="round" strokeLinejoin="round" d={section.icon} />
                </svg>
              </span>
              {section.title}
            </p>
            <div className="mt-2 space-y-1">
              {section.cards.map((card) => (
                <button
                  key={card.name}
                  type="button"
                  disabled={busy}
                  onClick={() => (canType ? onAsk(card.text) : onRun(card.info))}
                  className="flex min-h-[40px] w-full items-center justify-between gap-2 rounded-xl px-2 py-1.5 text-left text-gray-700 hover:bg-blue-50 hover:text-blue-700 disabled:opacity-50"
                >
                  <span className="min-w-0">{canType ? card.text : card.info.label}</span>
                  <span aria-hidden="true" className="text-gray-400">&rsaquo;</span>
                </button>
              ))}
            </div>
          </div>
        ))}
      </div>
    </div>
  );
};

export default AiWelcome;
