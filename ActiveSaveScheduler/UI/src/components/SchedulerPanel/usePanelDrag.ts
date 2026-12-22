
import { useCallback, useEffect, useRef, useState } from "react";
import type React from "react";
import { trigger, useValue } from "cs2/api";

import {
    CHANNEL,
    panelPositionSet$,
    panelPositionX$,
    panelPositionY$
} from "../../bindings";

interface PanelOffset {
    x: number;
    y: number;
}

interface DragState {
    pointerX: number;
    pointerY: number;
    panelLeft: number;
    panelTop: number;
    offsetX: number;
    offsetY: number;
    width: number;
    height: number;
    moved: boolean;
    currentOffsetX: number;
    currentOffsetY: number;
}

export const usePanelDrag = () => {
    const positionSet = useValue(panelPositionSet$);
    const savedX = useValue(panelPositionX$);
    const savedY = useValue(panelPositionY$);

    const [offset, setOffset] = useState<PanelOffset>({
        x: positionSet ? savedX : 0,
        y: positionSet ? savedY : 0
    });

    const [dragging, setDragging] = useState(false);

    const panelRef = useRef<HTMLDivElement>(null);
    const dragRef = useRef<DragState | null>(null);

    useEffect(() => {
        if (!dragRef.current) {
            setOffset({
                x: positionSet ? savedX : 0,
                y: positionSet ? savedY : 0
            });
        }
    }, [positionSet, savedX, savedY]);

    const finishDrag = useCallback(() => {
        const drag = dragRef.current;
        const panel = panelRef.current;

        if (!drag || !panel) {
            return;
        }

        dragRef.current = null;

        const finalOffset = {
            x: drag.currentOffsetX,
            y: drag.currentOffsetY
        };

        // Restore the original CSS positioning model.
        panel.style.left = "";
        panel.style.top = "";
        panel.style.right = "";
        panel.style.transform =
            `translate3d(${finalOffset.x}px, ${finalOffset.y}px, 0)`;

        setOffset(finalOffset);
        setDragging(false);

        if (drag.moved) {
            trigger(
                CHANNEL,
                "SetPanelPosition",
                finalOffset.x,
                finalOffset.y
            );
        }
    }, []);

    useEffect(() => {
        if (!dragging) {
            return;
        }

        const handleMove = (event: MouseEvent) => {
            const drag = dragRef.current;
            const panel = panelRef.current;

            if (!drag || !panel) {
                return;
            }

            const deltaX = event.clientX - drag.pointerX;
            const deltaY = event.clientY - drag.pointerY;

            if (deltaX !== 0 || deltaY !== 0) {
                drag.moved = true;
            }

            const proposedLeft = drag.panelLeft + deltaX;
            const proposedTop = drag.panelTop + deltaY;

            const maxLeft = Math.max(
                0,
                window.innerWidth - drag.width
            );

            const maxTop = Math.max(
                0,
                window.innerHeight - drag.height
            );

            const clampedLeft = Math.max(
                0,
                Math.min(proposedLeft, maxLeft)
            );

            const clampedTop = Math.max(
                0,
                Math.min(proposedTop, maxTop)
            );

            const nextOffsetX =
                drag.offsetX + clampedLeft - drag.panelLeft;

            const nextOffsetY =
                drag.offsetY + clampedTop - drag.panelTop;

            drag.currentOffsetX = nextOffsetX;
            drag.currentOffsetY = nextOffsetY;

            // Position using layout coordinates instead of transform.
            panel.style.right = "auto";
            panel.style.left = `${clampedLeft}px`;
            panel.style.top = `${clampedTop}px`;
            panel.style.transform = "none";
        };

        const handleUp = () => finishDrag();

        window.addEventListener("mousemove", handleMove);
        window.addEventListener("mouseup", handleUp);

        return () => {
            window.removeEventListener("mousemove", handleMove);
            window.removeEventListener("mouseup", handleUp);
        };
    }, [dragging, finishDrag]);

    // Keeps the panel fully on screen. Used after switching between the
    // normal and the mini panel (they share the right edge, so the wider
    // panel can otherwise extend past the left edge of the screen).
    const clampIntoView = useCallback(() => {
        const panel = panelRef.current;

        if (!panel || dragRef.current) {
            return;
        }

        const rect = panel.getBoundingClientRect();

        const deltaX = rect.left < 0
            ? -rect.left
            : rect.right > window.innerWidth
                ? window.innerWidth - rect.right
                : 0;

        const deltaY = rect.top < 0
            ? -rect.top
            : rect.bottom > window.innerHeight
                ? window.innerHeight - rect.bottom
                : 0;

        if (deltaX === 0 && deltaY === 0) {
            return;
        }

        const next = {
            x: Math.round(offset.x + deltaX),
            y: Math.round(offset.y + deltaY)
        };

        setOffset(next);
        trigger(CHANNEL, "SetPanelPosition", next.x, next.y);
    }, [offset]);

    const handleDragStart = useCallback(
        (event: React.MouseEvent<HTMLDivElement>) => {
            if (event.button !== 0) {
                return;
            }

            const panel = panelRef.current;

            if (!panel) {
                return;
            }

            event.preventDefault();

            const rect = panel.getBoundingClientRect();

            dragRef.current = {
                pointerX: event.clientX,
                pointerY: event.clientY,
                panelLeft: rect.left,
                panelTop: rect.top,
                offsetX: offset.x,
                offsetY: offset.y,
                width: rect.width,
                height: rect.height,
                moved: false,
                currentOffsetX: offset.x,
                currentOffsetY: offset.y
            };

            setDragging(true);
        },
        [offset]
    );

    return {
        panelRef,
        offset,
        dragging,
        handleDragStart,
        clampIntoView
    };
};
