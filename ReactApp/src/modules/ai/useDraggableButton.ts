import { useCallback, useEffect, useRef, useState, type CSSProperties, type MouseEvent, type PointerEvent } from 'react';

const STORAGE_KEY = 'aiButtonPosition';
const SIZE = 56;
const MARGIN = 8;
/** Movement below this is a tap, not a drag (fingers are never perfectly still). */
const DRAG_THRESHOLD = 6;

interface Position {
  x: number;
  y: number;
}

const clamp = ({ x, y }: Position): Position => {
  const { clientWidth, clientHeight } = document.documentElement;
  return {
    x: Math.min(Math.max(MARGIN, x), Math.max(MARGIN, clientWidth - SIZE - MARGIN)),
    y: Math.min(Math.max(MARGIN, y), Math.max(MARGIN, clientHeight - SIZE - MARGIN)),
  };
};

const readSaved = (): Position | null => {
  try {
    const value = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? 'null') as Position | null;
    return value && Number.isFinite(value.x) && Number.isFinite(value.y) ? value : null;
  } catch {
    return null;
  }
};

/** A floating button the user can drag anywhere on screen; the place is remembered in this browser. */
export function useDraggableButton(onTap: () => void) {
  // null = never moved: bottom right, high enough to clear paging and pay buttons.
  const [saved, setSaved] = useState<Position | null>(readSaved);
  const [, setViewport] = useState(0);
  const drag = useRef<{ offsetX: number; offsetY: number; startX: number; startY: number } | null>(null);
  /** True once the current press has moved far enough to count as a drag. */
  const dragged = useRef(false);

  useEffect(() => {
    const onResize = () => setViewport((count) => count + 1);
    window.addEventListener('resize', onResize);
    return () => window.removeEventListener('resize', onResize);
  }, []);

  const position = saved ? clamp(saved) : null;
  const style: CSSProperties = position ? { left: position.x, top: position.y } : { right: 16, bottom: 88 };

  const onPointerDown = useCallback((event: PointerEvent<HTMLButtonElement>) => {
    if (event.button !== 0) return;
    const box = event.currentTarget.getBoundingClientRect();
    drag.current = { offsetX: event.clientX - box.left, offsetY: event.clientY - box.top, startX: event.clientX, startY: event.clientY };
    dragged.current = false;
    event.currentTarget.setPointerCapture(event.pointerId);
  }, []);

  const onPointerMove = useCallback((event: PointerEvent<HTMLButtonElement>) => {
    const start = drag.current;
    if (!start) return;
    if (!dragged.current && Math.hypot(event.clientX - start.startX, event.clientY - start.startY) < DRAG_THRESHOLD) return;
    dragged.current = true;
    setSaved(clamp({ x: event.clientX - start.offsetX, y: event.clientY - start.offsetY }));
  }, []);

  const savePlace = useCallback(() => {
    setSaved((current) => {
      if (current) localStorage.setItem(STORAGE_KEY, JSON.stringify(current));
      return current;
    });
  }, []);

  // The tap is read from pointerup: after a touch drag some browsers do not send "click" for the next tap.
  const onPointerUp = () => {
    if (!drag.current) return;
    drag.current = null;
    if (dragged.current) savePlace();
    else onTap();
  };

  const onPointerCancel = () => {
    drag.current = null;
    if (dragged.current) savePlace();
  };

  /** Keyboard activation only (Enter or Space); pointer taps are handled above. */
  const onClick = (event: MouseEvent<HTMLButtonElement>) => {
    if (event.detail === 0) onTap();
  };

  return {
    style,
    /** The chat box opens on the same side of the screen as the button. */
    onLeft: position !== null && position.x + SIZE / 2 < document.documentElement.clientWidth / 2,
    handlers: { onPointerDown, onPointerMove, onPointerUp, onPointerCancel, onClick },
  };
}
