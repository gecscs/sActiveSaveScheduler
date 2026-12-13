
import React from "react";
import { trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { Portal, Button } from "cs2/ui";

import { CHANNEL, panelOpen$ } from "../../bindings";
import { usePanelDrag } from "./usePanelDrag";
import * as styles from "./SchedulerPanel.module.scss";

const TITLE_KEY = "ActiveSaveScheduler.UI.Title";

const SchedulerPanel = () => {
    const localization = useLocalization();
    const open = useValue(panelOpen$);

    const {
        panelRef,
        offset,
        dragging,
        handleDragStart
    } = usePanelDrag();

    if (!open) {
        return null;
    }

    return (
        <Portal>
            <div
                ref={panelRef}
                className={styles.panel}
                style={{
                    transform: `translate3d(${offset.x}px, ${offset.y}px, 0)`
                }}
            >
                <div
                    className={`${styles.header} ${dragging ? styles.dragging : ""}`}
                    onMouseDown={handleDragStart}
                >
                    <span className={styles.title}>
                        {localization.translate(TITLE_KEY) ?? TITLE_KEY}
                    </span>

                    <div onMouseDown={(event) => event.stopPropagation()}>
                        <Button
                            variant="icon"
                            onSelect={() => trigger(CHANNEL, "TogglePanel")}
                        >
                            <div
                                className="tinted-icon_iKo icon_PhD"
                                style={{
                                    maskImage: "url(Media/Glyphs/Close.svg)"
                                }}
                            />
                        </Button>
                    </div>
                </div>

                <div className={styles.body} />
            </div>
        </Portal>
    );
};

export default SchedulerPanel;
