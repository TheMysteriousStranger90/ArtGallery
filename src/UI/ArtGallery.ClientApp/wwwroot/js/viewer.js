// Used by Shared/ArtworkViewer.razor. Zooming and dragging stay in the browser: sending every pointer
// move to .NET would lag behind the finger.
const MAX_SCALE = 6;
const STEP = 1.5;
const PAN_STEP = 80;

let current = null;

// preview: the element with the image that is already on the page; it shows until the large one has loaded.
export async function open(dialog, preview) {
    if (current) {
        return;
    }

    // Full screen comes first: requested later, the page would cover the dialog.
    current = dialog;
    const isFullScreen = await enterFullScreen();

    // The page was left in the meantime.
    if (current !== dialog) {
        leaveFullScreen(isFullScreen);
        return;
    }

    dialog.showModal();
    start(dialog, preview, isFullScreen);
}

// False when the browser refuses (iPhone always does) or never answers (some built-in browsers):
// then the dialog simply fills the window.
async function enterFullScreen() {
    if (!document.fullscreenEnabled || document.fullscreenElement) {
        return false;
    }

    let isLate = false;
    const request = document.documentElement.requestFullscreen({ navigationUI: 'hide' }).then(() => {
        leaveFullScreen(isLate);
        return true;
    }, () => false);
    const timeout = new Promise(resolve => setTimeout(() => {
        isLate = true;
        resolve(false);
    }, 1500));

    return Promise.race([request, timeout]);
}

function leaveFullScreen(isOurs) {
    if (isOurs && document.fullscreenElement) {
        document.exitFullscreen();
    }
}

// For leaving the page while the viewer is open.
export function closeCurrent() {
    if (current?.open) {
        current.close();
    }

    current = null;
}

function start(dialog, preview, isFullScreen) {
    const stage = dialog.querySelector('[data-stage]');
    const picture = dialog.querySelector('[data-picture]');
    const percent = dialog.querySelector('[data-scale]');
    const listeners = new AbortController();
    const { signal } = listeners;
    const pointers = new Map();

    // 1 is the whole picture; x and y move its centre away from the centre of the stage.
    let scale = 1;
    let x = 0;
    let y = 0;

    const previewSource = preview?.querySelector('img')?.currentSrc;
    if (previewSource) {
        picture.style.backgroundImage = `url("${previewSource}")`;
    }

    function show() {
        // Looked up every time: ArtworkImage replaces the element when it falls back to another file.
        const image = picture.querySelector('img');
        const { clientWidth: width, clientHeight: height } = stage;
        const ratio = image?.naturalHeight ? image.naturalWidth / image.naturalHeight : width / height;
        const fittedWidth = Math.min(width, height * ratio);

        // The edge of the picture never comes further in than the edge of the stage.
        const maxX = Math.max(0, (fittedWidth * scale - width) / 2);
        const maxY = Math.max(0, (fittedWidth / ratio * scale - height) / 2);
        x = clamp(x, -maxX, maxX);
        y = clamp(y, -maxY, maxY);

        picture.style.transform = `translate(${x}px, ${y}px) scale(${scale})`;
        dialog.toggleAttribute('data-zoomed', scale > 1);
        percent.textContent = `${Math.round(scale * 100)}%`;

        // The browser takes a sharper file from srcset once the picture is larger than the one it has.
        if (image) {
            image.sizes = `${Math.ceil(scale * 100)}vw`;
        }
    }

    // Zooms around a point of the window (the centre by default), which stays where it is.
    function zoomTo(newScale, clientX, clientY) {
        const box = stage.getBoundingClientRect();
        const pointX = clientX === undefined ? 0 : clientX - box.left - box.width / 2;
        const pointY = clientY === undefined ? 0 : clientY - box.top - box.height / 2;
        const limited = clamp(newScale, 1, MAX_SCALE);

        x = pointX - (pointX - x) * (limited / scale);
        y = pointY - (pointY - y) * (limited / scale);
        scale = limited;
        show();
    }

    function pan(deltaX, deltaY) {
        x += deltaX;
        y += deltaY;
        show();
    }

    const actions = {
        in: () => zoomTo(scale * STEP),
        out: () => zoomTo(scale / STEP),
        fit: () => zoomTo(1),
        close: () => dialog.close()
    };

    const keys = {
        '+': actions.in,
        '=': actions.in,
        '-': actions.out,
        '_': actions.out,
        '0': actions.fit,
        ArrowLeft: () => pan(PAN_STEP, 0),
        ArrowRight: () => pan(-PAN_STEP, 0),
        ArrowUp: () => pan(0, PAN_STEP),
        ArrowDown: () => pan(0, -PAN_STEP)
    };

    dialog.addEventListener('click', event => {
        actions[event.target.closest('[data-action]')?.dataset.action]?.();
    }, { signal });

    dialog.addEventListener('keydown', event => {
        // Ctrl with + or - is the zoom of the browser.
        if (!event.ctrlKey && !event.metaKey && !event.altKey && keys[event.key]) {
            event.preventDefault();
            keys[event.key]();
        }
    }, { signal });

    // A pinch on a touchpad arrives as a wheel event too.
    stage.addEventListener('wheel', event => {
        event.preventDefault();
        withoutTransition(() =>
            zoomTo(scale * Math.exp(-event.deltaY * (event.deltaMode === 1 ? 0.05 : 0.002)), event.clientX, event.clientY));
    }, { signal, passive: false });

    stage.addEventListener('dblclick', event => {
        zoomTo(scale > 1 ? 1 : 2.5, event.clientX, event.clientY);
    }, { signal });

    stage.addEventListener('dragstart', event => event.preventDefault(), { signal });

    stage.addEventListener('pointerdown', event => {
        if (event.button === 0) {
            stage.setPointerCapture(event.pointerId);
            pointers.set(event.pointerId, event);
        }
    }, { signal });

    stage.addEventListener('pointermove', event => {
        if (!pointers.has(event.pointerId)) {
            return;
        }

        const before = centre(pointers);
        pointers.set(event.pointerId, event);
        const after = centre(pointers);

        withoutTransition(() => {
            pan(after.x - before.x, after.y - before.y);
            if (before.spread > 0) {
                zoomTo(scale * after.spread / before.spread, after.x, after.y);
            }
        });
    }, { signal });

    for (const name of ['pointerup', 'pointercancel']) {
        stage.addEventListener(name, event => pointers.delete(event.pointerId), { signal });
    }

    window.addEventListener('resize', show, { signal });
    // "load" does not bubble. The proportions are known only now.
    picture.addEventListener('load', show, { signal, capture: true });

    // Esc leaves the full screen of the browser without telling the dialog.
    document.addEventListener('fullscreenchange', () => {
        if (isFullScreen && !document.fullscreenElement) {
            dialog.close();
        }
    }, { signal });

    dialog.addEventListener('close', () => {
        listeners.abort();
        current = null;
        leaveFullScreen(isFullScreen);
    }, { once: true });

    function withoutTransition(change) {
        dialog.setAttribute('data-moving', '');
        change();
        clearTimeout(withoutTransition.timer);
        withoutTransition.timer = setTimeout(() => dialog.removeAttribute('data-moving'), 100);
    }

    show();
}

// The middle of the fingers, and how far they are apart (0 for one finger).
function centre(pointers) {
    const [first, second = first] = pointers.values();
    return {
        x: (first.clientX + second.clientX) / 2,
        y: (first.clientY + second.clientY) / 2,
        spread: Math.hypot(first.clientX - second.clientX, first.clientY - second.clientY)
    };
}

function clamp(value, min, max) {
    return Math.min(Math.max(value, min), max);
}
