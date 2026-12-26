import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useAuth } from '../../contexts/AuthContext';
import { getApiErrorMessage } from '../../services/api';
import {
  AI_SETTINGS_CHANGED_EVENT,
  aiService,
  type AiChatTurn,
  type AiFunctionInfo,
  type AiFunctionResult,
  type AiStatus,
} from './aiService';
import FunctionResultView from './FunctionResultView';
import UsageMeter from './UsageMeter';
import PresetForm from './PresetForm';
import { useDraggableButton } from './useDraggableButton';
import AiWelcome from './AiWelcome';
import { useCurrentBranch } from '../../hooks/useCurrentBranch';

type Message =
  | { id: number; at: number; from: 'user'; text: string }
  /** retry: the typed question to send again after a failed request. */
  | { id: number; at: number; from: 'assistant'; text: string; isError?: boolean; retry?: string }
  | { id: number; at: number; from: 'data'; name: string; result: AiFunctionResult };

type NewMessage = Message extends infer M ? (M extends Message ? Omit<M, 'id' | 'at'> : never) : never;

/** Floating button and chat box. Renders nothing unless the license and the user's role allow the assistant. */
const AiChat: React.FC = () => {
  const { selectedBranchId } = useAuth();
  const { getSelectedBranch } = useCurrentBranch();
  const [status, setStatus] = useState<AiStatus | null>(null);
  const [functions, setFunctions] = useState<AiFunctionInfo[]>([]);
  const [open, setOpen] = useState(false);
  const [messages, setMessages] = useState<Message[]>([]);
  const [question, setQuestion] = useState('');
  const [pending, setPending] = useState<AiFunctionInfo | null>(null);
  const [tab, setTab] = useState('');
  const [wide, setWide] = useState(false);
  const [busy, setBusy] = useState(false);
  const nextId = useRef(1);
  const endRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLTextAreaElement>(null);
  /** Bumped on branch change so that a late reply for the old branch is dropped. */
  const session = useRef(0);

  const refresh = useCallback(async () => {
    const current = session.current;
    try {
      const nextStatus = await aiService.getStatus();
      const nextFunctions = nextStatus.canUse ? await aiService.getFunctions() : [];
      if (current !== session.current) return;
      setStatus(nextStatus);
      setFunctions(nextFunctions);
    } catch {
      // The assistant is optional: if it cannot be reached, the POS carries on without it.
      if (current === session.current) setStatus(null);
    }
  }, []);

  const button = useDraggableButton(() => {
    setOpen(true);
    void refresh();
  });

  useEffect(() => {
    session.current += 1;
    setMessages([]);
    setPending(null);
    setBusy(false);
    void refresh();
  }, [selectedBranchId, refresh]);

  useEffect(() => {
    const onChanged = () => void refresh();
    window.addEventListener(AI_SETTINGS_CHANGED_EVENT, onChanged);
    return () => window.removeEventListener(AI_SETTINGS_CHANGED_EVENT, onChanged);
  }, [refresh]);

  useEffect(() => {
    if (!open) return;
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setOpen(false);
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [open]);

  useEffect(() => {
    // An empty chat starts at the greeting, not at the end of the cards under it.
    if (messages.length > 0 || busy) endRef.current?.scrollIntoView({ block: 'end' });
  }, [messages, busy, open]);

  // The box grows with what is typed, up to a few lines.
  useEffect(() => {
    const box = inputRef.current;
    if (!box) return;
    box.style.height = 'auto';
    box.style.height = `${Math.min(box.scrollHeight + 2, 128)}px`;
  }, [question, open]);

  if (!status?.canUse) return null;

  const add = (message: NewMessage) =>
    setMessages((previous) => [...previous, { ...message, id: nextId.current++, at: Date.now() } as Message]);

  const run = async (label: string, request: () => Promise<NewMessage[]>, retry?: string) => {
    const current = session.current;
    add({ from: 'user', text: label });
    setBusy(true);
    try {
      const replies = await request();
      if (current === session.current) replies.forEach(add);
    } catch (error) {
      if (current === session.current) {
        add({ from: 'assistant', text: getApiErrorMessage(error, 'The request failed. Please try again.'), isError: true, retry });
      }
    } finally {
      if (current === session.current) setBusy(false);
    }
  };

  const runFunction = (info: AiFunctionInfo, args?: Record<string, string>, label = info.label) => {
    setPending(null);
    void run(label, async () => [{ from: 'data', name: info.name, result: await aiService.runFunction(info.name, args) }]);
  };

  const ask = (suggested?: string) => {
    const text = (suggested ?? question).trim();
    if (!text || busy || !status.isAvailable) return;
    if (!suggested) setQuestion('');
    const history = toHistory(messages);
    void run(text, async () => {
      const answer = await aiService.ask(text, history);
      void refresh();
      if (!answer.succeeded) {
        return [{ from: 'assistant', text: [answer.message, answer.messageRomanUrdu].filter(Boolean).join('\n'), isError: true }];
      }
      const cards: NewMessage[] = (answer.results ?? []).map(({ name, result }) => ({ from: 'data', name, result }));
      return [{ from: 'assistant', text: answer.answer ?? '' }, ...cards];
    }, text);
  };

  const hasUsage = status.monthlyLimit > 0 || status.dailyLimit > 0;
  const tabs = [...groups.map((group) => group.label), 'More'].filter((label) => functions.some((info) => groupOf(info.name) === label));
  const activeTab = tabs.includes(tab) ? tab : tabs[0];

  const iconButton = 'flex h-10 w-10 shrink-0 items-center justify-center rounded-full text-white/90 hover:bg-white/20';

  const branchName = getSelectedBranch()?.name ?? (selectedBranchId === 0 ? 'All branches' : '');
  const newChat = () => {
    setMessages([]);
    setPending(null);
  };

  if (!open) {
    return (
      <button
        type="button"
        {...button.handlers}
        style={button.style}
        className="fixed z-[35] flex h-14 w-14 touch-none select-none items-center justify-center rounded-full bg-blue-600 text-white shadow-lg ring-4 ring-white/70 hover:bg-blue-700 active:cursor-grabbing print:hidden"
        aria-label="Open AI Assistant"
        title="AI Assistant (drag to move)"
      >
        <ChatIcon className="h-7 w-7" />
        {status.isWarning && <span className="absolute right-0 top-0 h-3.5 w-3.5 rounded-full border-2 border-white bg-amber-500" />}
      </button>
    );
  }

  return (
    <div
      role="dialog"
      aria-label="AI Assistant"
      className={`fixed inset-0 z-40 flex h-[100dvh] flex-col overflow-hidden bg-white print:hidden sm:rounded-2xl sm:border sm:border-gray-200 sm:shadow-2xl ${
        wide
          ? 'sm:inset-3 sm:h-auto'
          : `sm:inset-auto sm:bottom-4 sm:h-[min(680px,calc(100dvh-2rem))] sm:w-[420px] ${button.onLeft ? 'sm:left-4' : 'sm:right-4'}`
      }`}
    >
      <div className="flex shrink-0 items-center gap-2 bg-blue-600 py-2 pl-3 pr-2 text-white">
        <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-white/20">
          <ChatIcon className="h-5 w-5" />
        </span>
        <div className="min-w-0 flex-1">
          <h2 className="text-sm font-semibold leading-tight">AI Assistant</h2>
          <p className="flex items-center gap-1.5 text-xs text-white/80">
            <span className={`h-2 w-2 shrink-0 rounded-full ${status.isAvailable ? 'bg-green-400' : 'bg-amber-400'}`} />
            <span className="truncate">
              {status.isAvailable ? 'Online' : 'Quick buttons only'}
              {branchName && ` · ${branchName}`}
            </span>
          </p>
        </div>
        {messages.length > 0 && (
          <button type="button" onClick={newChat} disabled={busy} className={`${iconButton} disabled:opacity-40`} aria-label="New chat" title="New chat">
            <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2} aria-hidden="true">
              <path strokeLinecap="round" strokeLinejoin="round" d="M12 5v14M5 12h14" />
            </svg>
          </button>
        )}
        <button
          type="button"
          onClick={() => setWide((value) => !value)}
          className={`${iconButton} !hidden sm:!flex`}
          aria-label={wide ? 'Smaller chat' : 'Full screen chat'}
          aria-pressed={wide}
          title={wide ? 'Smaller' : 'Full screen'}
        >
          <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2} aria-hidden="true">
            <path strokeLinecap="round" strokeLinejoin="round" d={wide ? 'M4 14h6v6M20 10h-6V4M14 10l6-6M4 20l6-6' : 'M15 3h6v6M9 21H3v-6M21 3l-7 7M3 21l7-7'} />
          </svg>
        </button>
        <button type="button" onClick={() => setOpen(false)} className={`${iconButton} text-2xl leading-none`} aria-label="Close AI Assistant" title="Close">
          &times;
        </button>
      </div>

      {hasUsage && (
        <div className="grid shrink-0 grid-cols-2 gap-4 border-b border-gray-200 px-4 py-2">
          <UsageMeter label="Today" used={status.dailyUsed} limit={status.dailyLimit} />
          <UsageMeter label="This month" used={status.monthlyUsed} limit={status.monthlyLimit} />
        </div>
      )}

      {!status.isAvailable && (
        <div className="shrink-0 border-b border-amber-200 bg-amber-50 px-4 py-2 text-sm text-amber-800">
          <p>{status.message}</p>
          <p>{status.messageRomanUrdu}</p>
        </div>
      )}

      <div className="flex min-h-0 flex-1">
      {wide && (
        <nav className="hidden w-56 shrink-0 flex-col gap-1 overflow-y-auto border-r border-gray-200 bg-white p-3 text-sm md:flex" aria-label="Assistant topics">
          <button type="button" onClick={newChat} disabled={busy} className="mb-2 min-h-[40px] rounded-xl bg-blue-600 px-3 font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
            + New chat
          </button>
          {tabs.map((label) => (
            <button
              key={label}
              type="button"
              aria-current={label === activeTab}
              onClick={() => {
                setPending(null);
                setTab(label);
              }}
              className={`min-h-[36px] rounded-lg px-3 text-left ${label === activeTab ? 'bg-blue-50 font-semibold text-blue-700' : 'text-gray-600 hover:bg-gray-100'}`}
            >
              {label}
            </button>
          ))}
        </nav>
      )}
      <div className="flex min-w-0 flex-1 flex-col">
      <div className="min-h-0 flex-1 overflow-y-auto bg-gray-50 px-3 py-3 text-sm" aria-live="polite">
        <div className={`space-y-3 ${wide ? 'mx-auto max-w-3xl' : ''}`}>
        {messages.length === 0 && (
          <AiWelcome functions={functions} canType={status.isAvailable} wide={wide} busy={busy} onAsk={ask} onRun={(info) => runFunction(info)} />
        )}
        {messages.map((message) =>
          message.from === 'user' ? (
            <div key={message.id} className="flex flex-col items-end">
              <p dir="auto" className="max-w-[85%] whitespace-pre-wrap break-words rounded-2xl rounded-br-sm bg-blue-600 px-3 py-2 text-white">
                {message.text}
              </p>
              <span className="mt-0.5 text-[11px] text-gray-400">{timeOf(message.at)}</span>
            </div>
          ) : (
            <div key={message.id} className="flex items-start gap-2">
              <span className="mt-0.5 hidden h-7 w-7 shrink-0 items-center justify-center rounded-full bg-blue-100 text-blue-700 sm:flex">
                <ChatIcon className="h-4 w-4" />
              </span>
              <div className={`min-w-0 ${message.from === 'data' ? 'flex-1' : ''}`}>
              <div
                dir="auto"
                className={`${message.from === 'data' ? cardBubble : assistantBubble} ${
                  message.from === 'assistant' && message.isError ? 'bg-amber-50 text-amber-900' : 'bg-white text-gray-900'
                }`}
              >
                {message.from === 'data' ? (
                  <FunctionResultView
                    name={message.name}
                    result={message.result}
                    onPickCustomer={(code) => {
                      const info = functions.find((item) => item.name === message.name);
                      if (info && !busy) runFunction(info, { [info.parameters[0].name]: code }, `${info.label}: ${code}`);
                    }}
                  />
                ) : (
                  <p className="whitespace-pre-wrap">{message.text}</p>
                )}
              </div>
              <MessageActions
                at={message.at}
                text={message.from === 'assistant' && !message.isError ? message.text : ''}
                onRetry={message.from === 'assistant' && message.retry && !busy && status.isAvailable ? () => ask(message.retry) : undefined}
              />
              </div>
            </div>
          ),
        )}
        {busy && (
          <div className="flex justify-start" role="status" aria-label="Working">
            <div className={`${assistantBubble} flex gap-1 bg-white py-3`}>
              {[0, 150, 300].map((delay) => (
                <span key={delay} className="h-2 w-2 animate-bounce rounded-full bg-gray-400" style={{ animationDelay: `${delay}ms` }} />
              ))}
            </div>
          </div>
        )}
        <div ref={endRef} />
        </div>
      </div>

      <div className="shrink-0 border-t border-gray-200 bg-white px-3 py-3">
        <div className={`space-y-2 ${wide ? 'mx-auto max-w-3xl' : ''}`}>
        {tabs.length > 1 && !pending && (
          // The side list takes their place on a wide full screen.
          <div className={`-mx-1 flex gap-1 overflow-x-auto px-1 ${wide ? 'md:hidden' : ''}`} role="tablist" aria-label="Quick button groups">
            {tabs.map((label) => (
              <button
                key={label}
                type="button"
                role="tab"
                aria-selected={label === activeTab}
                onClick={() => setTab(label)}
                className={`min-h-[32px] shrink-0 rounded-lg px-2.5 text-xs font-semibold ${
                  label === activeTab ? 'bg-blue-600 text-white' : 'text-gray-600 hover:bg-gray-100'
                }`}
              >
                {label}
              </button>
            ))}
          </div>
        )}

        {functions.length > 0 && (
          <div className="flex max-h-[84px] flex-wrap gap-2 overflow-y-auto">
            {/* While one button asks for a period or name, the others make room; press it again to go back. */}
            {functions.filter((info) => (pending ? pending.name === info.name : groupOf(info.name) === activeTab)).map((info) => (
              <button
                key={info.name}
                type="button"
                disabled={busy}
                title={info.labelRomanUrdu}
                onClick={() => (needsInput(info) ? setPending(pending?.name === info.name ? null : info) : runFunction(info))}
                className={`min-h-[36px] rounded-full border px-3 text-sm disabled:opacity-50 ${
                  pending?.name === info.name ? 'border-blue-600 bg-blue-50 text-blue-700' : 'border-blue-200 text-blue-700 hover:bg-blue-50'
                }`}
              >
                {info.label}{pending?.name === info.name && ' ×'}
              </button>
            ))}
          </div>
        )}

        {pending && <PresetForm key={pending.name} info={pending} busy={busy} onRun={(args, label) => runFunction(pending, args, label)} />}

        {status.code !== 'disabled' && (
          <form
            className="flex items-end gap-2"
            onSubmit={(event) => {
              event.preventDefault();
              ask();
            }}
          >
            <textarea
              ref={inputRef}
              dir="auto"
              rows={1}
              value={question}
              disabled={!status.isAvailable}
              onChange={(event) => setQuestion(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === 'Enter' && !event.shiftKey) {
                  event.preventDefault();
                  ask();
                }
              }}
              maxLength={2000}
              placeholder="Ask about your business..."
              aria-label="Ask a question"
              className="min-h-[44px] min-w-0 flex-1 resize-none rounded-3xl border border-gray-300 px-4 py-2.5 text-base focus:border-blue-500 focus:outline-none disabled:bg-gray-100 sm:text-sm"
            />
            <button
              type="submit"
              disabled={busy || !status.isAvailable || !question.trim()}
              className="flex h-11 w-11 shrink-0 items-center justify-center rounded-full bg-blue-600 text-white disabled:opacity-50"
              aria-label="Send"
              title="Send"
            >
              <svg className="h-5 w-5" viewBox="0 0 24 24" fill="currentColor">
                <path d="M3 20.5v-6.8L14 12 3 10.3V3.5L22 12 3 20.5z" />
              </svg>
            </button>
          </form>
        )}

        <SupportContacts website={status.supportWebsite} phones={status.supportPhones ?? []} />
        </div>
      </div>
      </div>
      </div>
    </div>
  );
};

const timeOf = (at: number) => new Date(at).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' });

/** Under an answer: when it came, copying its text and trying a failed question again. */
const MessageActions: React.FC<{ at: number; text: string; onRetry?: () => void }> = ({ at, text, onRetry }) => {
  const [copied, setCopied] = useState(false);
  const button = 'min-h-[28px] px-1 font-medium text-blue-700 hover:underline';
  return (
    <div className="flex items-center gap-2 text-[11px] text-gray-400">
      <span>{timeOf(at)}</span>
      {/* The clipboard exists only on localhost and https. */}
      {text && navigator.clipboard && (
        <button
          type="button"
          className={button}
          onClick={() => void navigator.clipboard.writeText(text).then(() => setCopied(true), () => undefined)}
        >
          {copied ? 'Copied' : 'Copy'}
        </button>
      )}
      {onRetry && (
        <button type="button" className={button} onClick={onRetry}>
          Try again
        </button>
      )}
    </div>
  );
};

/** The vendor's help contacts: one quiet button that opens a card with large tap targets. */
const SupportContacts: React.FC<{ website?: string | null; phones: string[] }> = ({ website, phones }) => {
  const [open, setOpen] = useState(false);
  if (!website && phones.length === 0) return null;

  const number = 'flex min-h-[32px] items-center text-sm font-semibold text-gray-900 hover:text-blue-700 hover:underline';
  const tile = 'flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-blue-50 text-blue-600';

  return (
    // The card floats over the chat, so opening it does not squeeze what is being read.
    <div className="relative">
      {open && (
        <div className="absolute inset-x-0 bottom-full z-10 mb-2 rounded-2xl border border-gray-200 bg-white p-3 shadow-xl">
          <p className="text-sm font-semibold text-gray-900">AKHSoft Support</p>
          <p className="text-xs text-gray-500">Need help with your POS? We are one call away.</p>
          {phones.length > 0 && (
            <div className="mt-2 flex items-start gap-3 rounded-xl border border-gray-200 px-3 py-2">
              <span className={tile}>
                <LineIcon path={phoneIcon} />
              </span>
              <div className="min-w-0">
                <p className="text-xs text-gray-500">Call us</p>
                <div className="flex flex-wrap gap-x-4">
                  {phones.map((phone) => (
                    <a key={phone} href={`tel:${phone}`} className={number}>
                      {phone}
                    </a>
                  ))}
                </div>
              </div>
            </div>
          )}
          {website && (
            <a
              href={website}
              target="_blank"
              rel="noopener noreferrer"
              className="mt-2 flex min-h-[48px] items-center gap-3 rounded-xl border border-gray-200 px-3 py-2 hover:border-blue-300 hover:bg-blue-50"
            >
              <span className={tile}>
                <LineIcon path={globeIcon} />
              </span>
              <span className="min-w-0">
                <span className="block text-xs text-gray-500">Visit our website</span>
                <span className="block truncate text-sm font-semibold text-gray-900">
                  {website.replace(/^https?:\/\//, '').replace(/\/$/, '')}
                </span>
              </span>
            </a>
          )}
        </div>
      )}
      <button
        type="button"
        onClick={() => setOpen((value) => !value)}
        aria-expanded={open}
        className="mx-auto flex min-h-[32px] items-center gap-1.5 rounded-full px-3 text-xs font-medium text-gray-500 hover:bg-gray-100 hover:text-blue-700"
      >
        <LineIcon path={helpIcon} />
        {open ? 'Close support' : 'Help & Support'}
      </button>
    </div>
  );
};

const phoneIcon = 'M5 4h4l2 5-2.5 1.5a11 11 0 005 5L15 13l5 2v4a2 2 0 01-2 2A16 16 0 013 6a2 2 0 012-2z';
const globeIcon = 'M12 3a9 9 0 100 18 9 9 0 000-18zM3 12h18M12 3c2.5 2.5 3.8 5.5 3.8 9s-1.3 6.5-3.8 9c-2.5-2.5-3.8-5.5-3.8-9S9.5 5.5 12 3z';
const helpIcon = 'M12 21a9 9 0 100-18 9 9 0 000 18zM9.5 9.5a2.5 2.5 0 114 2c-1 .7-1.5 1.2-1.5 2.3M12 17h.01';

const LineIcon: React.FC<{ path: string }> = ({ path }) => (
  <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <path strokeLinecap="round" strokeLinejoin="round" d={path} />
  </svg>
);

/**
 * The questions of this chat with what was answered and shown, including button presses.
 * The server keeps only the newest ones and shortens long ones.
 */
const toHistory = (messages: Message[]): AiChatTurn[] => {
  const turns: { question: string; answer: string; data: unknown[] }[] = [];
  for (const message of messages) {
    if (message.from === 'user') {
      turns.push({ question: message.text, answer: '', data: [] });
      continue;
    }
    const turn = turns[turns.length - 1];
    if (!turn) continue;
    if (message.from === 'assistant') {
      if (!message.isError) turn.answer = message.text;
    } else if (message.result.status === 'Ok') {
      turn.data.push({ function: message.name, data: message.result.data });
    }
  }
  return turns
    .filter((turn) => turn.answer || turn.data.length > 0)
    .slice(-10)
    .map((turn) => ({
      question: turn.question,
      answer: turn.answer,
      data: turn.data.length > 0 ? JSON.stringify(turn.data).slice(0, 4000) : undefined,
    }));
};

/** The tabs above the quick buttons. A function that is in none of them goes under "More". */
const groups: { label: string; names: string[] }[] = [
  { label: 'Advisor', names: ['GetBusinessHealth', 'GetSalesForecast', 'GetWarnings'] },
  { label: 'Sales', names: ['GetSales', 'GetSalesBreakdown', 'GetProductSales', 'GetProductInfo'] },
  { label: 'Restaurant', names: ['GetRestaurantNow', 'GetRestaurantSales'] },
  { label: 'Medical', names: ['GetMedicineStock'] },
  { label: 'Profit', names: ['GetProfitLoss', 'GetProfitTrend', 'GetExpenses'] },
  { label: 'Stock', names: ['GetInventory', 'GetLowStock', 'GetStockAdjustments'] },
  { label: 'Purchase', names: ['GetPurchases', 'GetSupplierPayable'] },
  { label: 'Cash', names: ['GetCashAndBank', 'GetCashFlow'] },
  { label: 'Customers', names: ['GetCustomerInsights', 'GetCustomerBalance', 'GetCustomerCount', 'GetCustomerCredit', 'GetCreditAging'] },
  { label: 'Accounts', names: ['GetAccountBalances', 'GetAccountLedger', 'GetPartyLedger'] },
];

const groupOf = (name: string) => groups.find((group) => group.names.includes(name))?.label ?? 'More';

/** A period or a required name is asked for first; optional filters are for typed questions. */
const needsInput = (info: AiFunctionInfo) => info.parameters.some((p) => p.required || p.name === 'from' || p.name === 'view');

const assistantBubble = 'max-w-[92%] break-words rounded-2xl rounded-bl-sm border border-gray-200 px-3 py-2';
const cardBubble = 'w-full max-w-xl break-words rounded-2xl border border-gray-200 px-3 py-3 shadow-sm';

const ChatIcon: React.FC<{ className: string }> = ({ className }) => (
  <svg className={className} fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2} aria-hidden="true">
    <path strokeLinecap="round" strokeLinejoin="round" d="M8 10h.01M12 10h.01M16 10h.01M21 12c0 4.4-4 8-9 8-1.5 0-3-.3-4.2-.9L3 20l1.3-3.9A7.5 7.5 0 013 12c0-4.4 4-8 9-8s9 3.6 9 8z" />
  </svg>
);

/** Signed out there is no status to ask for, and the request itself would force a logout. */
const AiAssistant: React.FC = () => {
  const { isAuthenticated, selectedBranchId, user } = useAuth();
  if (!isAuthenticated || selectedBranchId === null) return null;
  return <AiChat key={user?.username} />;
};

export default AiAssistant;
