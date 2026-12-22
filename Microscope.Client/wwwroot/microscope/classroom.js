// The teacher arrives with the key in the address, after the #. It is kept for this tab only, so
// reloading works, and removed from the address, which may be projected or shared.
export function takeHostKey(code) {
    const name = `microscope.class.${code}`;
    const key = new URLSearchParams(location.hash.slice(1)).get('guia');
    if (key) {
        sessionStorage.setItem(name, key);
        history.replaceState(history.state, '', location.pathname);
    }
    return key ?? sessionStorage.getItem(name);
}

export async function copy(text) {
    try {
        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        return false; // No permission, or not on HTTPS.
    }
}
