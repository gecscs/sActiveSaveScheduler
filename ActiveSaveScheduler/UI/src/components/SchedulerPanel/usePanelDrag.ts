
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

        if (!drag) {
            return;
        }

        dragRef.current = null;
        setDragging(false);

        if (drag.moved) {
            trigger(
                CHANNEL,
                "SetPanelPosition",
                drag.currentOffsetX,
                drag.currentOffsetY
            );
        }
    }, []);

    useEffect(() => {
        if (!dragging) {
            return;
        }

        const handleMove = (event: MouseEvent) => {
            const drag = dragRef.current;

            if (!drag) {
                return;
            }

            const deltaX = event.clientX - drag.pointerX;
            const deltaY = event.clientY - drag.pointerY;

            if (deltaX !== 0 || deltaY !== 0) {
                drag.moved = true;
            }

            // Calculate the new offset from the original drag state.
            let nextX = drag.offsetX + deltaX;
            let nextY = drag.offsetY + deltaY;

            // Clamp the panel to the viewport.
            const maxX = Math.max(0, window.innerWidth - drag.width);
            const maxY = Math.max(0, window.innerHeight - drag.height);

            const initialLeft = Math.max(
                0,
                Math.min(window.innerWidth - drag.width,
                    window.innerWidth - 16 - drag.width + drag.offsetX)
            );

            const initialTop = 96 + drag.offsetY;

            const minOffsetX = -(window.innerWidth - 16 - drag.width);
            const maxOffsetX = 0;

            const minOffsetY = -96;
            const maxOffsetY = window.innerHeight - drag.height - 96;

            nextX = Math.max(minOffsetX, Math.min(nextX, maxOffsetX));
            nextY = Math.max(minOffsetY, Math.min(nextY, maxOffsetY));

            drag.currentOffsetX = nextX;
            drag.currentOffsetY = nextY;

            setOffset({
                x: nextX,
                y: nextY
            });
        };

        const handleUp = () => finishDrag();

        window.addEventListener("mousemove", handleMove);
        window.addEventListener("mouseup", handleUp);

        return () => {
            window.removeEventListener("mousemove", handleMove);
            window.removeEventListener("mouseup", handleUp);
        };
    }, [dragging, finishDrag]);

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
        handleDragStart
    };
};
