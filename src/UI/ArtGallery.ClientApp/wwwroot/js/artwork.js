// The API does not know the proportions of the images. When one loads, its frame ([data-hung]) gets them
// as --ratio, and the wall (.wall in components.css) lays the pictures out uncropped.
// "load" does not bubble, so it is caught on the way down.
document.addEventListener('load', event => {
    const image = event.target;
    if (image instanceof HTMLImageElement && image.naturalHeight > 0) {
        image.closest('[data-hung]')?.style.setProperty('--ratio', (image.naturalWidth / image.naturalHeight).toFixed(3));
    }
}, true);
