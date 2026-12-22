window.vacacionesInterop = {
    getItem: function (key) {
        try {
            return window.localStorage.getItem(key);
        } catch (e) {
            return null;
        }
    },
    setItem: function (key, value) {
        try {
            window.localStorage.setItem(key, value);
        } catch (e) {
            console.warn("No se pudo guardar en localStorage:", e);
        }
    },
    removeItem: function (key) {
        try {
            window.localStorage.removeItem(key);
        } catch (e) {
            console.warn("No se pudo limpiar localStorage:", e);
        }
    },
    copyText: async function (text) {
        try {
            if (navigator.clipboard && navigator.clipboard.writeText) {
                await navigator.clipboard.writeText(text);
                return true;
            }
        } catch (e) {
            // fallback abajo
        }
        try {
            const ta = document.createElement("textarea");
            ta.value = text;
            ta.style.position = "fixed";
            ta.style.opacity = "0";
            document.body.appendChild(ta);
            ta.focus();
            ta.select();
            const ok = document.execCommand("copy");
            document.body.removeChild(ta);
            return ok;
        } catch (e) {
            return false;
        }
    },
    downloadTextFile: function (filename, content, mimeType, includeUtf8Bom) {
        const parts = includeUtf8Bom ? ["\uFEFF", content] : [content];
        const blob = new Blob(parts, { type: mimeType || "text/plain;charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = filename;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};
