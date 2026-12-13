import { useCallback, useEffect, useRef, useState } from "react";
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
                offset.x,
                offset.y
            );
        }
    }, [offset]);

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

            const proposedLeft = drag.panelLeft + deltaX;
            const proposedTop = drag.panelTop + deltaY;

            const maxLeft = Math.max(0, window.innerWidth - drag.width);
            const maxTop = Math.max(0, window.innerHeight - drag.height);

            const clampedLeft = Math.max(0, Math.min(proposedLeft, maxLeft));
            const clampedTop = Math.max(0, Math.min(proposedTop, maxTop));

            setOffset({
                x: drag.offsetX + clampedLeft - proposedLeft,
                y: drag.offsetY + clampedTop - proposedTop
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
                panelLeft: rect.left,
                panelTop: rect.top,
                offsetX: offset.x,
                offsetY: offset.y,
                width: rect.width,
                height: rect.height,
                moved: false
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
