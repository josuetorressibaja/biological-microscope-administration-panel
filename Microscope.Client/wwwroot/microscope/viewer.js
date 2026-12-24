// Thin wrapper around OpenSeadragon. Everything that can be computed lives in C#; this only moves
// the image and reports what is on screen. Positions are in pixels of the full-size image.

let library;

function loadOpenSeadragon() {
    library ??= new Promise((resolve, reject) => {
        const script = document.createElement('script');
        script.src = new URL('./openseadragon.min.js', import.meta.url);
        script.onload = () => resolve(window.OpenSeadragon);
        script.onerror = () => {
            library = undefined;
            reject(new Error('OpenSeadragon could not be loaded.'));
        };
        document.head.append(script);
    });
    return library;
}

export async function create(stage, component) {
    const OpenSeadragon = await loadOpenSeadragon();
    const viewer = OpenSeadragon({
        element: stage,
        drawer: 'canvas',
        showNavigationControl: false,
        showNavigator: true,
        navigatorPosition: 'TOP_RIGHT',
        navigatorSizeRatio: 0.16,
        // The field is always full, as when looking through the eyepiece.
        homeFillsViewer: true,
        minZoomImageRatio: 1,
        maxZoomPixelRatio: 4,
        visibilityRatio: 1,
        constrainDuringPan: true,
        animationTime: 0.6,
        gestureSettingsMouse: { clickToZoom: false, dblClickToZoom: true },
        gestureSettingsTouch: { dblTapToZoom: true, flickEnabled: true },
    });

    const listeners = new AbortController();
    let frame = 0;
    let opening = 0;
    let tapping = false;
    let hovering = false;

    const image = () => viewer.world.getItemAt(0);
    const notify = (method, ...args) => {
        if (!listeners.signal.aborted) component.invokeMethodAsync(method, ...args);
    };

    function reportView() {
        cancelAnimationFrame(frame);
        frame = requestAnimationFrame(() => {
            if (!image() || listeners.signal.aborted) return;
            const center = image().viewportToImageCoordinates(viewer.viewport.getCenter(true));
            const size = viewer.viewport.getContainerSize();
            const scale = 1 / image().viewportToImageZoom(viewer.viewport.getZoom(true));
            notify('OnViewChanged', { centerX: center.x, centerY: center.y, scale, width: size.x, height: size.y });
        });
    }

    async function reportSettled() {
        if (!image() || listeners.signal.aborted) return;
        const zoom = viewer.viewport.getZoom() / viewer.viewport.getHomeZoom();
        const query = await component.invokeMethodAsync('OnViewSettled', zoom);
        if (query && !listeners.signal.aborted) history.replaceState(history.state, '', location.pathname + query);
    }

    viewer.addHandler('viewport-change', reportView);
    viewer.addHandler('resize', reportView);
    viewer.addHandler('animation-finish', reportSettled);
    viewer.addHandler('canvas-double-click', event => { event.preventDefaultAction = tapping; });

    const toImage = event => {
        const box = stage.getBoundingClientRect();
        const point = viewer.viewport.pointFromPixel(new OpenSeadragon.Point(event.clientX - box.left, event.clientY - box.top), true);
        return image().viewportToImageCoordinates(point);
    };
    viewer.addHandler('canvas-click', event => {
        if (!tapping || !event.quick || !image()) return;
        const point = toImage(event.originalEvent);
        notify('OnTap', point.x, point.y);
    });
    stage.addEventListener('pointermove', event => {
        if (!hovering || !image() || event.buttons) return;
        const point = toImage(event);
        notify('OnHover', point.x, point.y);
    }, { signal: listeners.signal });

    return {
        // Resolves to false if the image can't be shown, and does nothing if another one was asked for.
        open(tilesUrl, x, y, zoom) {
            const request = ++opening;
            return new Promise(resolve => {
                const finish = result => {
                    viewer.removeHandler('open', opened);
                    viewer.removeHandler('open-failed', failed);
                    resolve(result);
                };
                const opened = () => {
                    if (request !== opening) return finish(true);
                    viewer.viewport.zoomTo(viewer.viewport.getHomeZoom() * zoom, null, true);
                    viewer.viewport.panTo(image().imageToViewportCoordinates(x, y), true);
                    viewer.viewport.applyConstraints(true);
                    finish(true);
                    reportView();
                    reportSettled();
                };
                const failed = () => finish(request !== opening);
                viewer.addHandler('open', opened);
                viewer.addHandler('open-failed', failed);
                viewer.open(tilesUrl);
            });
        },
        zoomBy(factor) {
            viewer.viewport.zoomBy(factor);
            viewer.viewport.applyConstraints();
        },
        showWholeField() {
            viewer.viewport.goHome();
        },
        // Glides to a position, as when following someone else's microscope.
        moveTo(x, y, zoom) {
            if (!image()) return;
            viewer.viewport.zoomTo(viewer.viewport.getHomeZoom() * zoom);
            viewer.viewport.panTo(image().imageToViewportCoordinates(x, y));
            viewer.viewport.applyConstraints();
        },
        // While locked, the image can't be moved by hand.
        setLocked(locked) {
            viewer.setMouseNavEnabled(!locked);
            viewer.navigator?.setMouseNavEnabled(!locked);
        },
        // Moves so that a circle of the image is centered, with some of its surroundings.
        focusOn(x, y, radius) {
            const width = radius * 6;
            viewer.viewport.fitBoundsWithConstraints(
                image().imageToViewportRectangle(x - width / 2, y - width / 2, width, width));
        },
        // Whether taps on the image, and optionally the pointer's position, are reported.
        setTapping(taps, hover) {
            tapping = taps;
            hovering = hover;
        },
        dispose() {
            listeners.abort();
            cancelAnimationFrame(frame);
            viewer.destroy();
        },
    };
}

// Counts the image as opened. No one waits for the answer, and it survives leaving the page.
export function reportOpened(imageId, isFirst) {
    fetch('api/public/usage', {
        method: 'POST',
        keepalive: true,
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ imageId, isFirst }),
    }).catch(() => {});
}

export const canGoFullscreen = () => document.fullscreenEnabled === true;

export const toggleFullscreen = element =>
    document.fullscreenElement ? document.exitFullscreen() : element.requestFullscreen();

export async function copyLink() {
    try {
        await navigator.clipboard.writeText(location.href);
        return true;
    } catch {
        return false; // No permission, or not on HTTPS: the address bar already has the link.
    }
}
