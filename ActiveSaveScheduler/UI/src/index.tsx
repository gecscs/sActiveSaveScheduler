import React, { useCallback, useEffect, useRef, useState } from "react";
import { trigger, useValue } from "cs2/api";
import type { ModRegistrar } from "cs2/modding";
import { Button, Tooltip } from "cs2/ui";
import { useLocalization } from "cs2/l10n";
import { CHANNEL, panelOpen$, panelPositionSet$, panelPositionX$, panelPositionY$ } from "./bindings";
import icon from "./active-save-scheduler.svg";
import * as styles from "./index.module.scss";

let nativePanelClass = "";

const TITLE_KEY = "ActiveSaveScheduler.UI.Title";
const OPEN_KEY = "ActiveSaveScheduler.UI.OpenPanel";
const CLOSE_KEY = "ActiveSaveScheduler.UI.ClosePanel";

const Launcher = () => {
  const localization = useLocalization();
  const label = localization.translate(OPEN_KEY) ?? OPEN_KEY;
  return <Tooltip tooltip={label}>
    <Button variant="floating" src={icon} onSelect={() => trigger(CHANNEL, "TogglePanel")} />
  </Tooltip>;
};

const SchedulerPanel = () => {
  const localization = useLocalization();
  const open = useValue(panelOpen$);
  const positionSet = useValue(panelPositionSet$);
  const savedX = useValue(panelPositionX$);
  const savedY = useValue(panelPositionY$);
  const title = localization.translate(TITLE_KEY) ?? TITLE_KEY;
  const closeLabel = localization.translate(CLOSE_KEY) ?? CLOSE_KEY;

  const panelRef = useRef<HTMLDivElement>(null);
  const dragRef = useRef<{ pointerX: number; pointerY: number; left: number; top: number; moved: boolean } | null>(null);
  const [dragging, setDragging] = useState(false);
  const [position, setPosition] = useState<{ left: number; top: number }>(() => ({
    left: positionSet ? savedX : Math.max(16, window.innerWidth - 340),
    top: positionSet ? savedY : 96
  }));

  useEffect(() => {
    if (positionSet && !dragRef.current) setPosition({ left: savedX, top: savedY });
  }, [positionSet, savedX, savedY]);

  const finishDrag = useCallback(() => {
    const drag = dragRef.current;
    if (!drag) return;
    dragRef.current = null;
    setDragging(false);
    if (drag.moved) {
      const rect = panelRef.current?.getBoundingClientRect();
      if (rect) {
        const left = Math.max(0, Math.min(Math.round(position.left), Math.max(0, window.innerWidth - rect.width)));
        const top = Math.max(0, Math.min(Math.round(position.top), Math.max(0, window.innerHeight - rect.height)));
        setPosition({ left, top });
        trigger(CHANNEL, "SetPanelPosition", left, top);
      }
    }
  }, [position]);

  useEffect(() => {
    if (!dragging) return;
    const move = (event: MouseEvent) => {
      const drag = dragRef.current;
      if (!drag) return;
      const dx = event.clientX - drag.pointerX;
      const dy = event.clientY - drag.pointerY;
      if (dx !== 0 || dy !== 0) drag.moved = true;
      const rect = panelRef.current?.getBoundingClientRect();
      const width = rect?.width ?? 320;
      const height = rect?.height ?? 180;
      setPosition({
        left: Math.max(0, Math.min(drag.left + dx, window.innerWidth - width)),
        top: Math.max(0, Math.min(drag.top + dy, window.innerHeight - height))
      });
    };
    const up = () => finishDrag();
    window.addEventListener("mousemove", move);
    window.addEventListener("mouseup", up);
    return () => {
      window.removeEventListener("mousemove", move);
      window.removeEventListener("mouseup", up);
    };
  }, [dragging, finishDrag]);

  const beginDrag = (event: React.MouseEvent<HTMLDivElement>) => {
    if (event.button !== 0) return;
    event.preventDefault();
    const rect = panelRef.current?.getBoundingClientRect();
    if (!rect) return;
    dragRef.current = { pointerX: event.clientX, pointerY: event.clientY, left: rect.left, top: rect.top, moved: false };
    setDragging(true);
  };

  if (!open) return null;
  return <div ref={panelRef} className={`${styles.panel} ${nativePanelClass}`} style={{ left: position.left, top: position.top }}>
    <div className={styles.header} onMouseDown={beginDrag}>
      <span className={styles.title}>{title}</span>
      <Button variant="icon" onSelect={() => trigger(CHANNEL, "TogglePanel")}>{closeLabel}</Button>
    </div>
    <div className={styles.body} />
  </div>;
};

const register: ModRegistrar = registry => {
  // Use the game's panel theme classes rather than imposing a separate color palette.
  const base = registry.registry.get("game-ui/common/panel/panel.module.scss") as Record<string, string> | undefined;
  const theme = registry.registry.get("game-ui/common/panel/themes/default.module.scss") as Record<string, string> | undefined;
  nativePanelClass = [base?.panel, theme?.panel].filter(Boolean).join(" ");
  registry.append("GameTopRight", Launcher);
  registry.append("Game", SchedulerPanel);
};

export default register;
